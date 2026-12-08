using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using E2ETests.Keycloak;
using IntegrationMessaging.Infrastructure.Persistence;
using IntegrationTests.Keycloak;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Notification.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace E2ETests.IdentityAccess;

/// <summary>
/// E2E luồng <c>IntegrationClient</c> lấy <c>JwtBearer</c> qua OAuth2 client credentials (Service Account)
/// của Keycloak THẬT (Testcontainers, ST-P14-06/ST-P14-09, FR-22) rồi gọi API tạo <c>Notification</c>.
/// API chạy chế độ Keycloak (validate RS256/JWKS, đúng issuer/audience) và ánh xạ <c>realm_access.roles</c>
/// → RBAC: token IntegrationClient tạo được Notification; token SystemAdministrator bị từ chối (403).
/// </summary>
[Collection(E2ETests.Keycloak.KeycloakCollection.Name)]
public sealed class KeycloakClientCredentialsE2ETests : IAsyncLifetime
{
    private readonly KeycloakTestcontainerFixture _keycloak;
    private readonly PostgreSqlContainer _postgreSqlContainer = new PostgreSqlBuilder()
        .WithImage("postgres:16")
        .WithDatabase("notification_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    public KeycloakClientCredentialsE2ETests(KeycloakTestcontainerFixture keycloak)
    {
        _keycloak = keycloak;
    }

    public async Task InitializeAsync()
    {
        await _postgreSqlContainer.StartAsync();

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Database", _postgreSqlContainer.GetConnectionString());
            // Chế độ Keycloak trỏ tới realm test thật: validate RS256/JWKS/issuer/audience qua mạng container.
            builder.UseSetting("Keycloak:Authority", _keycloak.Authority);
            builder.UseSetting("Keycloak:Audience", KeycloakTestcontainerFixture.ApiAudience);
            builder.UseSetting("Keycloak:RequireHttpsMetadata", "false");
            builder.UseSetting("OpenTelemetry:Enabled", "true");
            builder.UseSetting("OpenTelemetry:Tracing:Enabled", "true");
            builder.UseSetting("OpenTelemetry:Metrics:Enabled", "true");
            builder.UseSetting("OpenTelemetry:Exporter:Console:Enabled", "false");
            builder.ConfigureTestServices(services =>
            {
                services.PostConfigure<HealthCheckServiceOptions>(options =>
                {
                    options.Registrations.Clear();
                    options.Registrations.Add(new HealthCheckRegistration(
                        "ready-stub",
                        new AlwaysHealthyHealthCheck(),
                        HealthStatus.Unhealthy,
                        tags: ["ready"]));
                });
            });
        });

        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<NotificationDbContext>();
            await dbContext.Database.MigrateAsync();
            var integrationDbContext = scope.ServiceProvider.GetRequiredService<IntegrationMessagingDbContext>();
            await integrationDbContext.Database.MigrateAsync();
        }

        _client = _factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
        await _postgreSqlContainer.DisposeAsync();
    }

    [Fact]
    public async Task CreateNotification_WithKeycloakClientCredentialsToken_ReturnsCreated()
    {
        var token = await _keycloak.GetClientCredentialsTokenAsync();

        using var request = BuildCreateRequest("idem-kc-e2e");
        request.Headers.Authorization = new AuthenticationHeaderValue(JwtBearerDefaults.AuthenticationScheme, token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<CreateNotificationResponsePayload>();
        Assert.NotNull(payload);
        Assert.NotEqual(Guid.Empty, payload!.NotificationId);
    }

    [Fact]
    public async Task CreateNotification_WithKeycloakSystemAdministratorToken_ReturnsForbidden()
    {
        var token = await _keycloak.GetPasswordTokenAsync(
            KeycloakTestcontainerFixture.SysAdminUsername,
            KeycloakTestcontainerFixture.SysAdminPassword);

        using var request = BuildCreateRequest("idem-kc-e2e-admin");
        request.Headers.Authorization = new AuthenticationHeaderValue(JwtBearerDefaults.AuthenticationScheme, token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private static HttpRequestMessage BuildCreateRequest(string idempotencyKey)
    {
        return new HttpRequestMessage(HttpMethod.Post, "/api/notifications")
        {
            Content = JsonContent.Create(new
            {
                idempotencyKey,
                recipient = "user@example.com",
                channel = "email",
                content = "Xin chao",
                notificationTemplateId = (Guid?)null
            })
        };
    }

    private sealed class AlwaysHealthyHealthCheck : IHealthCheck
    {
        public Task<HealthCheckResult> CheckHealthAsync(
            HealthCheckContext context,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(HealthCheckResult.Healthy());
    }

    private sealed record CreateNotificationResponsePayload(Guid NotificationId, string Status);
}
