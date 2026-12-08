using BuildingBlocks.SharedKernel.Api;
using IdentityAccess.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;

namespace IdentityAccess.Presentation;

/// <summary>
/// Phương thức mở rộng cấu hình xác thực JWT Bearer cho module IdentityAccess.
/// Chỉ còn một chế độ (DEC-010/DEC-025): <b>Keycloak</b> — validate token do Keycloak phát bằng RS256
/// qua JWKS của realm, đúng issuer/audience. Cơ chế phát token HS256 nội bộ đã gỡ ở ST-P14-08; nhánh
/// VALIDATE HS256 chuyển tiếp đã gỡ ở ST-P14-09 (DEC-025 — thay DEC-012 dual-mode).
/// </summary>
public static class JwtBearerAuthenticationExtensions
{
    /// <summary>
    /// Đăng ký xác thực JWT Bearer theo chế độ Keycloak. Bắt buộc cấu hình <c>Keycloak:Authority</c>;
    /// thiếu cấu hình sẽ ném lỗi rõ ràng (không còn fallback HS256 nội bộ).
    /// </summary>
    /// <param name="services">Tập hợp dịch vụ của ứng dụng.</param>
    /// <param name="configuration">Cấu hình ứng dụng.</param>
    /// <returns>Tập hợp dịch vụ để chuỗi cấu hình.</returns>
    public static IServiceCollection AddIdentityAccessJwtBearerAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var keycloakOptions = KeycloakAuthenticationOptions.FromConfiguration(configuration)
            ?? throw new InvalidOperationException(
                "Keycloak authentication is not configured. Configure 'Keycloak:Authority' (DEC-010/DEC-025).");

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options => ConfigureKeycloak(options, keycloakOptions));

        return services;
    }

    /// <summary>
    /// Cấu hình validate token Keycloak: RS256 qua JWKS của realm, đúng issuer/audience, kiểm tra hạn.
    /// </summary>
    private static void ConfigureKeycloak(JwtBearerOptions options, KeycloakAuthenticationOptions keycloak)
    {
        options.Authority = keycloak.Authority;
        if (keycloak.MetadataAddress is not null)
        {
            options.MetadataAddress = keycloak.MetadataAddress;
        }

        options.RequireHttpsMetadata = keycloak.RequireHttpsMetadata;

        var validateAudience = !string.IsNullOrWhiteSpace(keycloak.Audience);

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = keycloak.Authority,
            ValidateAudience = validateAudience,
            ValidAudience = keycloak.Audience,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            // Chỉ chấp nhận chữ ký bất đối xứng RS256 (khóa công khai từ JWKS); loại HS256.
            ValidAlgorithms = new[] { SecurityAlgorithms.RsaSha256 },
            ClockSkew = TimeSpan.FromMinutes(1)
        };

        var events = BuildJwtBearerEvents();

        // Ánh xạ realm/client roles của Keycloak → vai trò nghiệp vụ (ClaimTypes.Role) để RBAC
        // hiện có hoạt động không đổi (FR-24, DEC-013).
        events.OnTokenValidated = static context =>
        {
            if (context.Principal?.Identity is ClaimsIdentity identity)
            {
                KeycloakRoleClaimsMapper.ApplyRoleClaims(identity);
            }

            return Task.CompletedTask;
        };

        options.Events = events;
    }

    /// <summary>
    /// Sự kiện trả về ProblemDetails nhất quán cho 401/403.
    /// </summary>
    private static JwtBearerEvents BuildJwtBearerEvents()
    {
        return new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();

                if (context.HttpContext.Response.HasStarted)
                {
                    return;
                }

                await Results.Problem(
                        title: "Unauthorized",
                        detail: "Authentication is required to access this resource.",
                        statusCode: StatusCodes.Status401Unauthorized,
                        instance: context.HttpContext.Request.Path,
                        extensions: new Dictionary<string, object?> { ["code"] = ApiProblemCodes.Unauthorized })
                    .ExecuteAsync(context.HttpContext);
            },
            OnForbidden = async context =>
            {
                if (context.HttpContext.Response.HasStarted)
                {
                    return;
                }

                await Results.Problem(
                        title: "Forbidden",
                        detail: "You do not have permission to access this resource.",
                        statusCode: StatusCodes.Status403Forbidden,
                        instance: context.HttpContext.Request.Path,
                        extensions: new Dictionary<string, object?> { ["code"] = ApiProblemCodes.Forbidden })
                    .ExecuteAsync(context.HttpContext);
            }
        };
    }
}
