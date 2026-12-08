using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Delivery.Domain.InAppNotifications;
using Delivery.Infrastructure.Persistence;
using E2ETests.Keycloak;
using IdentityAccess.Domain.EndUserProfiles;
using IdentityAccess.Infrastructure.Persistence;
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

namespace E2ETests.Delivery;

/// <summary>
/// E2E luồng <c>EndUser</c> xác thực qua Keycloak THẬT (Testcontainers, ST-P14-07/ST-P14-09, FR-25):
/// token RS256 mang <c>sub</c> cố định của realm test; <c>EndUserProfile</c> liên kết <c>sub</c> →
/// <c>ExternalUserId</c>; API chế độ Keycloak lọc in-app theo <c>ExternalUserId</c> đã phân giải, và
/// trả 403 khi hồ sơ bị khóa.
/// </summary>
[Collection(E2ETests.Keycloak.KeycloakCollection.Name)]
public sealed class EndUserInAppKeycloakE2ETests : IAsyncLifetime
{
    private const string ExternalUser = "ext-end-user";
    private const string LockedExternalUser = "ext-locked-user";

    private readonly KeycloakTestcontainerFixture _keycloak;
    private readonly PostgreSqlContainer _postgreSqlContainer = new PostgreSqlBuilder()
        .WithImage("postgres:16")
        .WithDatabase("notification_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    public EndUserInAppKeycloakE2ETests(KeycloakTestcontainerFixture keycloak)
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
            await scope.ServiceProvider.GetRequiredService<NotificationDbContext>().Database.MigrateAsync();
            await scope.ServiceProvider.GetRequiredService<IntegrationMessagingDbContext>().Database.MigrateAsync();
            await scope.ServiceProvider.GetRequiredService<DeliveryDbContext>().Database.MigrateAsync();
            await scope.ServiceProvider.GetRequiredService<IdentityAccessDbContext>().Database.MigrateAsync();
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
    public async Task GetInAppNotifications_WithKeycloakEndUserToken_ReturnsOwnItems()
    {
        await SeedProfileAsync(ExternalUser, KeycloakTestcontainerFixture.EndUserSubject, locked: false);
        var ownId = await SeedInAppAsync(ExternalUser, "Mine", "Content");
        await SeedInAppAsync("ext-someone-else", "Other", "Content");

        var token = await _keycloak.GetPasswordTokenAsync(
            KeycloakTestcontainerFixture.EndUserUsername,
            KeycloakTestcontainerFixture.EndUserPassword);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/in-app-notifications?page=1&pageSize=10");
        request.Headers.Authorization = new AuthenticationHeaderValue(JwtBearerDefaults.AuthenticationScheme, token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<GetInAppNotificationsResponsePayload>();
        Assert.NotNull(payload);
        Assert.Single(payload!.Items);
        Assert.Equal(ownId, payload.Items[0].Id);
    }

    [Fact]
    public async Task GetInAppNotifications_WithLockedEndUserProfile_ReturnsForbidden()
    {
        await SeedProfileAsync(LockedExternalUser, KeycloakTestcontainerFixture.EndUserSubject, locked: true);
        await SeedInAppAsync(LockedExternalUser, "Mine", "Content");

        var token = await _keycloak.GetPasswordTokenAsync(
            KeycloakTestcontainerFixture.EndUserUsername,
            KeycloakTestcontainerFixture.EndUserPassword);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/in-app-notifications");
        request.Headers.Authorization = new AuthenticationHeaderValue(JwtBearerDefaults.AuthenticationScheme, token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private async Task SeedProfileAsync(string externalUserId, string keycloakSubject, bool locked)
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityAccessDbContext>();
        var profile = EndUserProfile.Create(Guid.NewGuid(), externalUserId, $"Display {externalUserId}", null, null);
        profile.LinkKeycloakSubject(keycloakSubject);
        if (locked)
        {
            profile.Lock();
        }

        dbContext.EndUserProfiles.Add(profile);
        await dbContext.SaveChangesAsync();
    }

    private async Task<Guid> SeedInAppAsync(string recipientUserId, string title, string content)
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<DeliveryDbContext>();
        var entity = InAppNotification.Create(Guid.NewGuid(), Guid.NewGuid(), recipientUserId, title, content);
        dbContext.InAppNotifications.Add(entity);
        await dbContext.SaveChangesAsync();
        return entity.Id;
    }

    private sealed class AlwaysHealthyHealthCheck : IHealthCheck
    {
        public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
            Task.FromResult(HealthCheckResult.Healthy());
    }

    private sealed record InAppNotificationResponsePayload(
        Guid Id,
        Guid NotificationId,
        string RecipientUserId,
        string? Title,
        string? Content,
        string ReadStatus,
        DateTime CreatedAtUtc,
        DateTime? ReadAtUtc);

    private sealed record GetInAppNotificationsResponsePayload(
        IReadOnlyList<InAppNotificationResponsePayload> Items,
        int TotalCount,
        int Page,
        int PageSize);
}
