using BuildingBlocks.SharedKernel.Constants;
using IdentityAccess.Domain;
using IdentityAccess.Presentation;
using IntegrationTests.TestAuth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;

namespace IntegrationTests.IdentityAccess;

/// <summary>
/// Integration test cho phân quyền RBAC ở tầng Presentation: policy theo vai trò trả về đúng
/// 401/403/OK và endpoint ẩn danh cho qua. Dùng TestAuthHandler (ST-P14-09) để đóng dấu vai trò —
/// việc validate token Keycloak thật được kiểm ở KeycloakJwtBearerIntegrationTests.
/// </summary>
public sealed class RbacAuthorizationIntegrationTests
{
    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_ReturnsUnauthorizedProblemDetails()
    {
        await using var app = await CreateTestAppAsync();
        using var client = app.GetTestClient();

        var response = await client.GetAsync("/protected/system-admin");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(StatusCodes.Status401Unauthorized, problem.Status);
        Assert.Equal("Unauthorized", problem.Title);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithWrongRole_ReturnsForbiddenProblemDetails()
    {
        await using var app = await CreateTestAppAsync();
        using var client = app.GetTestClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/protected/system-admin");
        request.AddTestAuth(RbacRoles.BusinessOperator, "test-user");

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(StatusCodes.Status403Forbidden, problem.Status);
        Assert.Equal("Forbidden", problem.Title);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithCorrectRole_ReturnsOk()
    {
        await using var app = await CreateTestAppAsync();
        using var client = app.GetTestClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/protected/system-admin");
        request.AddTestAuth(RbacRoles.SystemAdministrator, "test-user");

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task AnonymousEndpoint_WithoutToken_ReturnsOk()
    {
        await using var app = await CreateTestAppAsync();
        using var client = app.GetTestClient();

        var response = await client.GetAsync("/public");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task<WebApplication> CreateTestAppAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = "Development"
        });

        builder.WebHost.UseTestServer();

        // Dùng TestAuthHandler làm scheme mặc định (ST-P14-09): kiểm RBAC policy độc lập với
        // validate token Keycloak. 401 khi không có token, 403 sai vai trò, OK đúng vai trò.
        builder.Services.AddAuthentication(TestAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(
                TestAuthenticationHandler.SchemeName, static _ => { });
        builder.Services.AddIdentityAccessRbacAuthorization();

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapGet("/public", () => Results.Ok(new { status = "ok" }))
            .AllowAnonymous();

        app.MapGet("/protected/system-admin", () => Results.Ok(new { status = "ok" }))
            .RequireAuthorization(RbacPolicies.SystemAdministrator);

        await app.StartAsync();
        return app;
    }
}
