using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace E2ETests.OpenApi;

/// <summary>
/// E2E kiểm tra tài liệu OpenAPI sinh ra để Scalar hiển thị tường minh:
/// khai báo security scheme Bearer, operationId/summary cho endpoint, gắn security + 401/403
/// cho endpoint yêu cầu xác thực và KHÔNG gắn cho endpoint ẩn danh (ST-P14 Scalar refactor).
/// </summary>
public sealed class OpenApiDocumentE2ETests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public OpenApiDocumentE2ETests(WebApplicationFactory<Program> factory)
    {
        _client = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting(
                "ConnectionStrings:Database",
                "Host=localhost;Port=5432;Database=notification_test;Username=postgres;Password=postgres");
            builder.UseSetting("JWT_ISSUER", "e2e-issuer");
            builder.UseSetting("JWT_AUDIENCE", "e2e-audience");
            builder.UseSetting("JWT_SIGNING_KEY", "e2e-test-signing-key-min-32-chars-000001");
            builder.UseSetting("OpenTelemetry:Enabled", "false");
        }).CreateClient();
    }

    [Fact]
    public async Task OpenApiDocument_WhenRequested_ReturnsOkJson()
    {
        var response = await _client.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task OpenApiDocument_DeclaresBearerSecurityScheme()
    {
        using var document = await GetDocumentAsync();

        var scheme = document.RootElement
            .GetProperty("components")
            .GetProperty("securitySchemes")
            .GetProperty("Bearer");

        Assert.Equal("http", scheme.GetProperty("type").GetString());
        Assert.Equal("bearer", scheme.GetProperty("scheme").GetString());
        Assert.Equal("JWT", scheme.GetProperty("bearerFormat").GetString());
    }

    [Fact]
    public async Task OpenApiDocument_ProtectedOperation_HasOperationIdSummaryAndSecurity()
    {
        using var document = await GetDocumentAsync();

        var operation = document.RootElement
            .GetProperty("paths")
            .GetProperty("/api/notifications")
            .GetProperty("post");

        Assert.Equal("CreateNotification", operation.GetProperty("operationId").GetString());
        Assert.False(string.IsNullOrWhiteSpace(operation.GetProperty("summary").GetString()));

        // Gắn yêu cầu security Bearer.
        var security = operation.GetProperty("security");
        Assert.True(
            security.EnumerateArray().Any(requirement => requirement.TryGetProperty("Bearer", out _)),
            "Endpoint yêu cầu xác thực phải tham chiếu security scheme Bearer.");

        // Bổ sung phản hồi 401/403.
        var responses = operation.GetProperty("responses");
        Assert.True(responses.TryGetProperty("401", out _));
        Assert.True(responses.TryGetProperty("403", out _));
    }

    [Fact]
    public async Task OpenApiDocument_AnonymousOperation_HasNoBearerSecurityRequirement()
    {
        using var document = await GetDocumentAsync();

        var operation = document.RootElement
            .GetProperty("paths")
            .GetProperty("/api/auth/login")
            .GetProperty("post");

        Assert.Equal("Login", operation.GetProperty("operationId").GetString());

        if (operation.TryGetProperty("security", out var security))
        {
            Assert.False(
                security.EnumerateArray().Any(requirement => requirement.TryGetProperty("Bearer", out _)),
                "Endpoint ẩn danh không được gắn yêu cầu security Bearer.");
        }
    }

    private async Task<JsonDocument> GetDocumentAsync()
    {
        var response = await _client.GetAsync("/openapi/v1.json");
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync();
        return JsonDocument.Parse(json);
    }
}
