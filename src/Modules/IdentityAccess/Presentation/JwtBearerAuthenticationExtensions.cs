using BuildingBlocks.SharedKernel.Api;
using IdentityAccess.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace IdentityAccess.Presentation;

/// <summary>
/// Phương thức mở rộng cấu hình xác thực JWT Bearer cho module IdentityAccess.
/// </summary>
public static class JwtBearerAuthenticationExtensions
{
    /// <summary>
    /// Đăng ký xác thực JWT Bearer và cấu hình kiểm tra token.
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

        var jwtOptions = JwtOptions.FromConfiguration(configuration);
        var signingKeyBytes = Encoding.UTF8.GetBytes(jwtOptions.SigningKey);

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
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

                options.Events = new JwtBearerEvents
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
            });

        return services;
    }
}
