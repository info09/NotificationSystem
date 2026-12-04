using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using IdentityAccess.Domain;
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

namespace E2ETests.IdentityAccess;

/// <summary>
/// E2E luồng <c>IntegrationClient</c> lấy <c>JwtBearer</c> qua OAuth2 client credentials (Service Account)
/// của Keycloak rồi gọi API tạo <c>Notification</c> (ST-P14-06, FR-22). API chạy ở chế độ Keycloak
/// (validate RS256/JWKS, đúng issuer/audience) và ánh xạ <c>realm_access.roles</c> → RBAC.
/// Tự chứa: tiêm JWKS tĩnh (khóa RSA) thay cho gọi mạng tới Keycloak thật — test với Keycloak thật
/// (Testcontainers) thuộc ST-P14-09.
/// </summary>
public sealed class KeycloakClientCredentialsE2ETests : IAsyncLifetime
{
    private const string Authority = "https://idp.e2e/realms/notification-system";
    private const string Audience = "notification-system-api";
    private const string KeyId = "e2e-rsa-key";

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
            // Bật chế độ Keycloak (có Keycloak:Authority → validate RS256/JWKS/issuer/audience).
            builder.UseSetting("Keycloak:Authority", Authority);
            builder.UseSetting("Keycloak:Audience", Audience);
            builder.UseSetting("Keycloak:RequireHttpsMetadata", "false");
            builder.UseSetting("OpenTelemetry:Enabled", "true");
            builder.UseSetting("OpenTelemetry:Tracing:Enabled", "true");
            builder.UseSetting("OpenTelemetry:Metrics:Enabled", "true");
            builder.UseSetting("OpenTelemetry:Exporter:Console:Enabled", "false");
            builder.ConfigureTestServices(services =>
            {
                // Tiêm JWKS tĩnh (khóa công khai RSA) để không gọi mạng tới Keycloak thật.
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
        _rsa.Dispose();
    }

    [Fact]
    public async Task CreateNotification_WithKeycloakClientCredentialsToken_ReturnsCreated()
    {
        using var request = BuildCreateRequest("idem-kc-e2e");
        request.Headers.Authorization = new AuthenticationHeaderValue(
            JwtBearerDefaults.AuthenticationScheme,
            CreateClientCredentialsToken(RbacRoles.IntegrationClient));

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<CreateNotificationResponsePayload>();
        Assert.NotNull(payload);
        Assert.NotEqual(Guid.Empty, payload!.NotificationId);
    }

    [Fact]
    public async Task CreateNotification_WithKeycloakSystemAdministratorToken_ReturnsForbidden()
    {
        using var request = BuildCreateRequest("idem-kc-e2e-admin");
        request.Headers.Authorization = new AuthenticationHeaderValue(
            JwtBearerDefaults.AuthenticationScheme,
            CreateClientCredentialsToken(RbacRoles.SystemAdministrator));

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

    private string CreateClientCredentialsToken(string realmRole)
    {
        var key = new RsaSecurityKey(_rsa) { KeyId = KeyId };
        var credentials = new SigningCredentials(key, SecurityAlgorithms.RsaSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, "b1a2c3d4-service-account-integration-client"),
            new("azp", "integration-client"),
            new("realm_access", $"{{\"roles\":[\"{realmRole}\",\"offline_access\"]}}", JsonClaimValueTypes.Json)
        };

        var now = DateTime.UtcNow;
        var token = new JwtSecurityToken(
            issuer: Authority,
            audience: Audience,
            claims: claims,
            notBefore: now,
            expires: now.AddMinutes(10),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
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
