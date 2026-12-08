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
/// Integration test ánh xạ realm/client roles của token Keycloak THẬT (Testcontainers, ST-P14-09)
/// → vai trò nghiệp vụ RBAC áp vào policy hiện có (FR-24, DEC-013): token realm role được cấp/từ chối
/// đúng policy; client credentials (service account mang realm role IntegrationClient) được nhận ở
/// policy NotificationRead; token chỉ mang role mặc định của Keycloak (EndUser) bị từ chối policy quản trị.
/// </summary>
[Collection(KeycloakCollection.Name)]
public sealed class KeycloakRbacRoleMappingIntegrationTests
{
    private readonly KeycloakTestcontainerFixture _keycloak;

    public KeycloakRbacRoleMappingIntegrationTests(KeycloakTestcontainerFixture keycloak)
    {
        _keycloak = keycloak;
    }

    [Fact]
    public async Task AdminOnlyEndpoint_WithSystemAdministratorRealmRole_ReturnsOk()
    {
        var token = await _keycloak.GetPasswordTokenAsync(
            KeycloakTestcontainerFixture.SysAdminUsername,
            KeycloakTestcontainerFixture.SysAdminPassword);

        await using var app = await CreateTestAppAsync();
        using var client = app.GetTestClient();
        using var request = BuildRequest("/admin-only", token);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task AdminOnlyEndpoint_WithBusinessOperatorRealmRole_ReturnsForbidden()
    {
        var token = await _keycloak.GetPasswordTokenAsync(
            KeycloakTestcontainerFixture.OperatorUsername,
            KeycloakTestcontainerFixture.OperatorPassword);

        await using var app = await CreateTestAppAsync();
        using var client = app.GetTestClient();
        using var request = BuildRequest("/admin-only", token);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task NotificationReadEndpoint_WithIntegrationClientRole_ReturnsOk()
    {
        var token = await _keycloak.GetClientCredentialsTokenAsync();

        await using var app = await CreateTestAppAsync();
        using var client = app.GetTestClient();
        using var request = BuildRequest("/notification-read", token);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task AdminOnlyEndpoint_WithOnlyKeycloakDefaultRoles_ReturnsForbidden()
    {
        // EndUser không có vai trò nghiệp vụ, chỉ các role mặc định của Keycloak ⇒ không khớp RbacRoles.
        var token = await _keycloak.GetPasswordTokenAsync(
            KeycloakTestcontainerFixture.EndUserUsername,
            KeycloakTestcontainerFixture.EndUserPassword);

        await using var app = await CreateTestAppAsync();
        using var client = app.GetTestClient();
        using var request = BuildRequest("/admin-only", token);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AdminOnlyEndpoint_WithIntegrationClientRole_ReturnsForbidden()
    {
        var token = await _keycloak.GetClientCredentialsTokenAsync();

        await using var app = await CreateTestAppAsync();
        using var client = app.GetTestClient();
        using var request = BuildRequest("/admin-only", token);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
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

        app.MapGet("/admin-only", () => Results.Ok(new { status = "ok" }))
            .RequireAuthorization(RbacPolicies.SystemAdministrator);
        app.MapGet("/notification-read", () => Results.Ok(new { status = "ok" }))
            .RequireAuthorization(RbacPolicies.NotificationRead);

        await app.StartAsync();
        return app;
    }
}
