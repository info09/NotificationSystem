using Administration.Application.Abstractions;
using Administration.Application.AuditLogs;
using Administration.Application.Dashboard;
using Administration.Application.DeadLetterQueue;
using Administration.Infrastructure.Dashboard;
using Administration.Infrastructure.DeadLetterQueue;
using BuildingBlocks.SharedKernel.Auditing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Administration.Infrastructure.Persistence;

/// <summary>
/// Phương thức mở rộng đăng ký persistence cho module Administration.
/// </summary>
public static class AdministrationPersistenceServiceCollectionExtensions
{
    /// <summary>
    /// Đăng ký DbContext và các thành phần persistence của module Administration.
    /// </summary>
    /// <param name="services">Tập hợp dịch vụ của ứng dụng.</param>
    /// <param name="configuration">Cấu hình ứng dụng.</param>
    /// <returns>Tập hợp dịch vụ để chuỗi cấu hình.</returns>
    public static IServiceCollection AddAdministrationPersistence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var connectionString = configuration.GetConnectionString("Database");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Connection string 'Database' is not configured.");
        }

        services.AddDbContext<AdministrationDbContext>(options =>
            options.UseNpgsql(connectionString, npgsqlOptions =>
                npgsqlOptions.MigrationsAssembly(typeof(AdministrationDbContext).Assembly.FullName)
                    .MigrationsHistoryTable("__EFMigrationsHistory", "administration")));

        // Bind section "RabbitMq" rồi áp biến môi trường RABBITMQ_* (nhất quán với IntegrationMessaging
        // và HealthCheck). Nếu không, options về mặc định localhost:15672 -> trong container gọi Management
        // API sai host (Connection refused). Management API dùng cho tính năng Hàng đợi thư chết (DLQ).
        services.Configure<AdministrationRabbitMqOptions>(options =>
        {
            configuration.GetSection(AdministrationRabbitMqOptions.SectionName).Bind(options);

            options.Host = configuration["RABBITMQ_HOST"] ?? configuration["RabbitMq:Host"] ?? options.Host;
            options.UserName = configuration["RABBITMQ_USER"] ?? configuration["RabbitMq:UserName"] ?? options.UserName;
            options.Password = configuration["RABBITMQ_PASSWORD"] ?? configuration["RabbitMq:Password"] ?? options.Password;
            options.VirtualHost = configuration["RABBITMQ_VHOST"] ?? configuration["RabbitMq:VirtualHost"] ?? options.VirtualHost;

            var portValue = configuration["RABBITMQ_PORT"] ?? configuration["RabbitMq:Port"];
            if (int.TryParse(portValue, out var port))
            {
                options.Port = port;
            }

            var managementPortValue = configuration["RABBITMQ_MANAGEMENT_PORT"] ?? configuration["RabbitMq:ManagementPort"];
            if (int.TryParse(managementPortValue, out var managementPort))
            {
                options.ManagementPort = managementPort;
            }
        });
        services.AddHttpClient(nameof(RabbitMqDeadLetterQueueGateway));
        services.AddScoped<IDeadLetterQueueGateway, RabbitMqDeadLetterQueueGateway>();
        services.AddScoped<IAdministrationAuditLogWriter, AdministrationAuditLogWriter>();
        services.AddScoped<IAuditLogRecorder, AuditLogRecorder>();
        services.AddScoped<IAuditLogRecordRepository, AuditLogRecordRepository>();
        services.AddScoped<IDeadLetterResendRequestRepository, DeadLetterResendRequestRepository>();
        services.AddScoped<GetDeadLetterMessagesUseCase>();
        services.AddScoped<ResendDeadLetterMessageUseCase>();
        services.AddScoped<GetAuditLogsUseCase>();
        services.TryAddScoped<INotificationStatusSummaryReader, DefaultNotificationStatusSummaryReader>();
        services.TryAddScoped<IDashboardHealthSummaryReader, DefaultDashboardHealthSummaryReader>();
        services.AddScoped<GetDashboardSummaryUseCase>();

        return services;
    }
}
