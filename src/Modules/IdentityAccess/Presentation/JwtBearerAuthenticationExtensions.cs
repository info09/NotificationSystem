using BuildingBlocks.SharedKernel.Api;
using IdentityAccess.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;

namespace IdentityAccess.Presentation;

/// <summary>
/// Phương thức mở rộng cấu hình xác thực JWT Bearer cho module IdentityAccess.
/// Hỗ trợ hai chế độ (DEC-010/DEC-012):
/// - <b>Keycloak</b> (khi cấu hình <c>Keycloak:Authority</c>): validate token do Keycloak phát bằng
///   RS256 qua JWKS của realm, đúng issuer/audience.
/// - <b>JWT nội bộ (HS256)</b>: chỉ còn nhánh VALIDATE token cho giai đoạn chuyển tiếp/test (cơ chế
///   phát token HS256 nội bộ đã gỡ ở ST-P14-08; nhánh validate này gỡ cùng việc đại tu test ở ST-P14-09).
/// </summary>
public static class JwtBearerAuthenticationExtensions
{
    /// <summary>
    /// Đăng ký xác thực JWT Bearer. Tự chọn chế độ Keycloak nếu đã cấu hình, ngược lại validate JWT nội bộ (HS256) — nhánh chuyển tiếp.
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

        var keycloakOptions = KeycloakAuthenticationOptions.FromConfiguration(configuration);

        var authenticationBuilder = services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme);

        if (keycloakOptions is not null)
        {
            authenticationBuilder.AddJwtBearer(options => ConfigureKeycloak(options, keycloakOptions));
        }
        else
        {
            var jwtOptions = JwtOptions.FromConfiguration(configuration);
            authenticationBuilder.AddJwtBearer(options => ConfigureInternalHs256(options, jwtOptions));
        }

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
    /// Cấu hình validate token JWT nội bộ (HS256) — nhánh chuyển tiếp (gỡ cùng đại tu test ở ST-P14-09).
    /// </summary>
    private static void ConfigureInternalHs256(JwtBearerOptions options, JwtOptions jwtOptions)
    {
        var signingKeyBytes = Encoding.UTF8.GetBytes(jwtOptions.SigningKey);

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(signingKeyBytes),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };

        options.Events = BuildJwtBearerEvents();
    }

    /// <summary>
    /// Sự kiện trả về ProblemDetails nhất quán cho 401/403 (dùng chung cho cả hai chế độ).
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
