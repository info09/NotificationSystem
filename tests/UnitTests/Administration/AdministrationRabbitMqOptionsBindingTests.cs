using Administration.Infrastructure.DeadLetterQueue;
using Administration.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace UnitTests.Administration;

/// <summary>
/// Unit test cho việc bind cấu hình RabbitMQ (gồm cả Management API cho Hàng đợi thư chết)
/// của module Administration từ biến môi trường RABBITMQ_* — nhất quán với IntegrationMessaging.
/// </summary>
public sealed class AdministrationRabbitMqOptionsBindingTests
{
    [Fact]
    public void AddAdministrationPersistence_BindsRabbitMqOptionsFromEnvironmentVariables()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Database"] = "Host=localhost;Database=notification;Username=postgres;Password=postgres",
                ["RABBITMQ_HOST"] = "rabbitmq",
                ["RABBITMQ_PORT"] = "5673",
                ["RABBITMQ_MANAGEMENT_PORT"] = "15673",
                ["RABBITMQ_USER"] = "user",
                ["RABBITMQ_PASSWORD"] = "pass",
                ["RABBITMQ_VHOST"] = "/app"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddAdministrationPersistence(configuration);

        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<AdministrationRabbitMqOptions>>().Value;

        Assert.Equal("rabbitmq", options.Host);
        Assert.Equal(5673, options.Port);
        Assert.Equal(15673, options.ManagementPort);
        Assert.Equal("user", options.UserName);
        Assert.Equal("pass", options.Password);
        Assert.Equal("/app", options.VirtualHost);
    }

    [Fact]
    public void AddAdministrationPersistence_WhenRabbitMqEnvAbsent_KeepsDefaults()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Database"] = "Host=localhost;Database=notification;Username=postgres;Password=postgres"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddAdministrationPersistence(configuration);

        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<AdministrationRabbitMqOptions>>().Value;

        Assert.Equal("localhost", options.Host);
        Assert.Equal(5672, options.Port);
        Assert.Equal(15672, options.ManagementPort);
    }
}
