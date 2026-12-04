using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using Delivery.Domain.InAppNotifications;
using Delivery.Infrastructure.Persistence;
using IdentityAccess.Domain.EndUserProfiles;
using IdentityAccess.Infrastructure.Persistence;
using IntegrationMessaging.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Notification.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace E2ETests.Delivery;

/// <summary>
/// E2E luồng <c>EndUser</c> xác thực qua Keycloak (token RS256 mang <c>sub</c>) để truy xuất
/// <c>InAppNotification</c> của mình (ST-P14-07, FR-25). <c>EndUserProfile</c> liên kết <c>sub</c> →
/// <c>ExternalUserId</c>; API chạy chế độ Keycloak (validate RS256/JWKS/issuer/audience) và lọc in-app theo
/// <c>ExternalUserId</c> đã phân giải; hồ sơ bị khóa → 403. Tự chứa: JWKS tĩnh (khóa RSA) thay Keycloak thật
/// (test Keycloak thật thuộc ST-P14-09).
/// </summary>
public sealed class EndUserInAppKeycloakE2ETests : IAsyncLifetime
{
    private const string Authority = "https://idp.e2e/realms/notification-system";
    private const string Audience = "notification-system-api";
    private const string KeyId = "e2e-enduser-rsa-key";

    private const string SubjectUser = "kc-sub-end-user";
    private const string ExternalUser = "ext-end-user";
    private const string LockedSubjectUser = "kc-sub-locked-user";
    private const string LockedExternalUser = "ext-locked-user";

    private readonly RSA _rsa = RSA.Create(2048);
    private readonly PostgreSqlContainer _postgreSqlContainer = new PostgreSqlBuilder()
        .WithImage("postgres:16")
        .WithDatabase("notification_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        await _postgreSqlContainer.StartAsync();

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Database", _postgreSqlContainer.GetConnectionString());
            builder.UseSetting("Keycloak:Authority", Authority);
            builder.UseSetting("Keycloak:Audience", Audience);
            builder.UseSetting("Keycloak:RequireHttpsMetadata", "false");
            builder.UseSetting("OpenTelemetry:Enabled", "true");
            builder.UseSetting("OpenTelemetry:Tracing:Enabled", "true");
            builder.UseSetting("OpenTelemetry:Metrics:Enabled", "true");
            builder.UseSetting("OpenTelemetry:Exporter:Console:Enabled", "false");
            builder.ConfigureTestServices(services =>
            {
                services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
                {
                    var configuration = new OpenIdConnectConfiguration { Issuer = Authority };
                    configuration.SigningKeys.Add(new RsaSecurityKey(_rsa) { KeyId = KeyId });
                    options.Configuration = configuration;
                    options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(configuration);
                });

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
        _rsa.Dispose();
    }

    [Fact]
    public async Task GetInAppNotifications_WithKeycloakEndUserToken_ReturnsOwnItems()
    {
        await SeedProfileAsync(ExternalUser, SubjectUser, locked: false);
        var ownId = await SeedInAppAsync(ExternalUser, "Mine", "Content");
        await SeedInAppAsync("ext-someone-else", "Other", "Content");

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/in-app-notifications?page=1&pageSize=10");
        request.Headers.Authorization = new AuthenticationHeaderValue(
            JwtBearerDefaults.AuthenticationScheme,
            CreateEndUserToken(SubjectUser));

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
        await SeedProfileAsync(LockedExternalUser, LockedSubjectUser, locked: true);
        await SeedInAppAsync(LockedExternalUser, "Mine", "Content");

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/in-app-notifications");
        request.Headers.Authorization = new AuthenticationHeaderValue(
            JwtBearerDefaults.AuthenticationScheme,
            CreateEndUserToken(LockedSubjectUser));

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

    private string CreateEndUserToken(string subject)
    {
        var key = new RsaSecurityKey(_rsa) { KeyId = KeyId };
        var credentials = new SigningCredentials(key, SecurityAlgorithms.RsaSha256);

        var now = DateTime.UtcNow;
        var token = new JwtSecurityToken(
            issuer: Authority,
            audience: Audience,
            claims: [new Claim(JwtRegisteredClaimNames.Sub, subject)],
            notBefore: now,
            expires: now.AddMinutes(10),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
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
