using BuildingBlocks.SharedKernel.Constants;
using IdentityAccess.Presentation;
using IntegrationTests.Keycloak;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;

namespace IntegrationTests.IdentityAccess;

/// <summary>
/// Integration test luồng <c>IntegrationClient</c> lấy <c>JwtBearer</c> qua OAuth2 client credentials
/// (Service Account) của Keycloak THẬT (Testcontainers, ST-P14-06/ST-P14-09, FR-22). Token Service Account
/// mang vai trò nghiệp vụ <c>IntegrationClient</c> ở <c>realm_access</c> và đúng audience; endpoint policy
/// <see cref="RbacPolicies.IntegrationClient"/> cho phép token này, từ chối vai trò khác và khi không có token.
/// </summary>
[Collection(KeycloakCollection.Name)]
public sealed class KeycloakClientCredentialsIntegrationTests
{
    private readonly KeycloakTestcontainerFixture _keycloak;

    public KeycloakClientCredentialsIntegrationTests(KeycloakTestcontainerFixture keycloak)
    {
        _keycloak = keycloak;
    }

    [Fact]
    public async Task IntegrationClientEndpoint_WithServiceAccountIntegrationClientToken_ReturnsOk()
    {
        var token = await _keycloak.GetClientCredentialsTokenAsync();

        await using var app = await CreateTestAppAsync();
        using var client = app.GetTestClient();
        using var request = BuildRequest("/integration-client-only", token);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task IntegrationClientEndpoint_WithBusinessOperatorToken_ReturnsForbidden()
    {
        var token = await _keycloak.GetPasswordTokenAsync(
            KeycloakTestcontainerFixture.OperatorUsername,
            KeycloakTestcontainerFixture.OperatorPassword);

        await using var app = await CreateTestAppAsync();
        using var client = app.GetTestClient();
        using var request = BuildRequest("/integration-client-only", token);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task IntegrationClientEndpoint_WithoutToken_ReturnsUnauthorized()
    {
        await using var app = await CreateTestAppAsync();
        using var client = app.GetTestClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/integration-client-only");

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static HttpRequestMessage BuildRequest(string path, string token)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue(JwtBearerDefaults.AuthenticationScheme, token);
        return request;
    }

    private async Task<WebApplication> CreateTestAppAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = "Development"
        });

        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Keycloak:Authority"] = _keycloak.Authority,
            ["Keycloak:Audience"] = KeycloakTestcontainerFixture.ApiAudience,
            ["Keycloak:RequireHttpsMetadata"] = "false"
        });

        builder.Services.AddIdentityAccessJwtBearerAuthentication(builder.Configuration);
        builder.Services.AddIdentityAccessRbacAuthorization();

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapGet("/integration-client-only", () => Results.Ok(new { status = "ok" }))
            .RequireAuthorization(RbacPolicies.IntegrationClient);

        await app.StartAsync();
        return app;
    }
}
