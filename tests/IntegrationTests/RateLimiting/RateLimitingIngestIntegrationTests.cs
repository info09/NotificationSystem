using System.Net;
using System.Net.Http.Json;
using IdentityAccess.Domain;
using IntegrationMessaging.Infrastructure.Persistence;
using IntegrationTests.TestAuth;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Notification.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace IntegrationTests.RateLimiting;

/// <summary>
/// Integration test chính sách rate-limit "ingest" trên endpoint nạp liệu (ST-P14-09): hạ ngưỡng
/// cửa sổ xuống 1 req qua cấu hình (RATE_LIMIT_INGEST_PERMIT) để request vượt ngưỡng trả về 429
/// kèm ProblemDetails mã RateLimitExceeded. Dùng TestAuthHandler để qua RBAC; phân vùng theo sub.
/// </summary>
public sealed class RateLimitingIngestIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgreSqlContainer = TestcontainersConfiguration.CreatePostgreSqlBuilder().Build();
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        await _postgreSqlContainer.StartAsync();

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Database", _postgreSqlContainer.GetConnectionString());
            // Hạ ngưỡng "ingest" xuống 1 req/cửa sổ để kích 429 một cách tất định.
            builder.UseSetting("RATE_LIMIT_INGEST_PERMIT", "1");
            builder.UseSetting("RATE_LIMIT_INGEST_WINDOW_SECONDS", "60");
            builder.UseTestAuthentication();
        });

        using (var scope = _factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<NotificationDbContext>().Database.MigrateAsync();
            await scope.ServiceProvider.GetRequiredService<IntegrationMessagingDbContext>().Database.MigrateAsync();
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
    public async Task CreateNotification_WhenExceedingIngestLimit_ReturnsTooManyRequestsProblemDetails()
    {
        using var firstRequest = CreateAuthorizedRequest("idem-rate-1");
        var firstResponse = await _client.SendAsync(firstRequest);
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);

        using var secondRequest = CreateAuthorizedRequest("idem-rate-2");
        var secondResponse = await _client.SendAsync(secondRequest);

        Assert.Equal(HttpStatusCode.TooManyRequests, secondResponse.StatusCode);
        Assert.Equal("application/problem+json", secondResponse.Content.Headers.ContentType?.MediaType);

        var problem = await secondResponse.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.TooManyRequests, problem!.Status);
    }

    private static HttpRequestMessage CreateAuthorizedRequest(string idempotencyKey)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/notifications")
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

        request.AddTestAuth(RbacRoles.IntegrationClient, "integration-client-rate");
        return request;
    }
}
