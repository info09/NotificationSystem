using Administration.Application.Abstractions;
using Administration.Presentation;
using Api.Modules.Dashboard;
using BuildingBlocks.Observability;
using BuildingBlocks.SharedKernel.Api;
using BuildingBlocks.SharedKernel.Repository;
using Delivery.Presentation;
using IdentityAccess.Presentation;
using IntegrationMessaging.Presentation;
using Notification.Presentation;
using System.Threading.RateLimiting;
using TemplateConfiguration.Presentation;

namespace Api.Modules;

/// <summary>
/// Lớp tiện ích đăng ký tất cả module nghiệp vụ vào DI container.
/// Gọi từ Program.cs khi khởi động ứng dụng.
/// </summary>
public static class ModuleServiceCollectionExtensions
{
    /// <summary>
    /// Đăng ký dịch vụ cross-cutting và tất cả module vào IServiceCollection.
    /// </summary>
    /// <param name="services">Tập hợp dịch vụ của ứng dụng.</param>
    /// <param name="configuration">Cấu hình ứng dụng.</param>
    public static IServiceCollection AddModules(
        this IServiceCollection services,
        IConfiguration configuration)
    {

        // Đăng ký IHttpContextAccessor để lấy userId từ JWT token trong handler
        //services.AddHttpContextAccessor();

        services.AddScoped(typeof(IRepository<>), typeof(RepositoryBase<>));

        //services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Danh sách các module initializer, gọi ConfigureServices cho mỗi module
        IModuleInitializer[] modules =
        [
            new AdministrationModuleInitializer(),
            new DeliveryModuleInitializer(),
            new IdentityAccessModuleInitializer(),
            new IntegrationMessagingModuleInitializer(),
            new NotificationModuleInitializer(),
            new TemplateConfigurationModuleInitializer()
        ];

        foreach (var module in modules)
        {
            module.ConfigureServices(services, configuration);
            services.AddSingleton(module);
        }

        services.AddScoped<INotificationStatusSummaryReader, NotificationStatusSummaryReaderAdapter>();
        services.AddScoped<IDashboardHealthSummaryReader, DashboardHealthSummaryReaderAdapter>();

        // Cors
        var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        if (allowedOrigins.Length == 0)
        {
            var allowedOriginsValue = configuration["Cors:AllowedOrigins"]
                ?? configuration["CORS__ALLOWED_ORIGINS"];
            if (!string.IsNullOrWhiteSpace(allowedOriginsValue))
            {
                allowedOrigins = allowedOriginsValue
                    .Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            }
        }

        services.AddCors(options =>
        {
            options.AddPolicy("DefaultCors", policy =>
            {
                if (allowedOrigins.Length > 0)
                {
                    policy.WithOrigins(allowedOrigins)
                        .AllowAnyHeader()
                        .AllowAnyMethod();
                }
            });
        });

        // Rate Limiter
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                if (context.HttpContext.Response.HasStarted)
                {
                    return;
                }

                context.HttpContext.Response.ContentType = "application/problem+json";
                await Results.Problem(
                        title: "Too Many Requests",
                        detail: "Rate limit exceeded. Please retry later.",
                        statusCode: StatusCodes.Status429TooManyRequests,
                        instance: context.HttpContext.Request.Path,
                        extensions: new Dictionary<string, object?> { ["code"] = ApiProblemCodes.RateLimitExceeded })
                    .ExecuteAsync(context.HttpContext);
            };

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
            {
                var key = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 6000,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                });
            });

            options.AddPolicy("auth-strict", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));

            options.AddPolicy("ingest", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.User.FindFirst("sub")?.Value
                        ?? httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                        ?? httpContext.Connection.RemoteIpAddress?.ToString()
                        ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 6000,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));
        });

        return services;
    }
}

