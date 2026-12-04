using BuildingBlocks.SharedKernel.Constants;
using IdentityAccess.Domain;
using IdentityAccess.Presentation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;

namespace IntegrationTests.IdentityAccess;

/// <summary>
/// Integration test ánh xạ realm/client roles của token Keycloak → vai trò nghiệp vụ RBAC áp vào
/// policy hiện có (FR-24, DEC-013): token mang realm role được cấp/từ chối đúng theo policy;
/// client role (resource_access) cũng được nhận; role lạ của Keycloak bị bỏ qua.
/// Tự chứa: tiêm khóa RSA tĩnh thay cho gọi mạng tới Keycloak thật (test Keycloak thật thuộc ST-P14-09).
/// </summary>
public sealed class KeycloakRbacRoleMappingIntegrationTests
{
    private const string Authority = "https://idp.test/realms/notification-system";
    private const string Audience = "notification-system-api";
    private const string KeyId = "test-rsa-key";

    [Fact]
    public async Task AdminOnlyEndpoint_WithSystemAdministratorRealmRole_ReturnsOk()
    {
        using var rsa = RSA.Create(2048);
        await using var app = await CreateTestAppAsync(rsa);
        using var client = app.GetTestClient();
        using var request = BuildRequest("/admin-only", CreateToken(rsa, realmRoles: [RbacRoles.SystemAdministrator]));

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task AdminOnlyEndpoint_WithBusinessOperatorRealmRole_ReturnsForbidden()
    {
        using var rsa = RSA.Create(2048);
        await using var app = await CreateTestAppAsync(rsa);
        using var client = app.GetTestClient();
        using var request = BuildRequest("/admin-only", CreateToken(rsa, realmRoles: [RbacRoles.BusinessOperator]));

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task NotificationReadEndpoint_WithIntegrationClientClientRole_ReturnsOk()
    {
        using var rsa = RSA.Create(2048);
        await using var app = await CreateTestAppAsync(rsa);
        using var client = app.GetTestClient();
        using var request = BuildRequest(
            "/notification-read",
            CreateToken(rsa, clientRoles: ("integration-client", [RbacRoles.IntegrationClient])));

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task AdminOnlyEndpoint_WithOnlyKeycloakDefaultRoles_ReturnsForbidden()
    {
        using var rsa = RSA.Create(2048);
        await using var app = await CreateTestAppAsync(rsa);
        using var client = app.GetTestClient();
        using var request = BuildRequest("/admin-only", CreateToken(rsa, realmRoles: ["offline_access", "uma_authorization"]));

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AdminOnlyEndpoint_WithIntegrationClientRole_ReturnsForbidden()
    {
        using var rsa = RSA.Create(2048);
        await using var app = await CreateTestAppAsync(rsa);
        using var client = app.GetTestClient();
        using var request = BuildRequest(
            "/admin-only",
            CreateToken(rsa, clientRoles: ("integration-client", [RbacRoles.IntegrationClient])));

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private static HttpRequestMessage BuildRequest(string path, string token)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue(JwtBearerDefaults.AuthenticationScheme, token);
        return request;
    }

    private static async Task<WebApplication> CreateTestAppAsync(RSA rsa)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = "Development"
        });

        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Keycloak:Authority"] = Authority,
            ["Keycloak:Audience"] = Audience,
            ["Keycloak:RequireHttpsMetadata"] = "false"
        });

        builder.Services.AddIdentityAccessJwtBearerAuthentication(builder.Configuration);
        builder.Services.AddIdentityAccessRbacAuthorization();

        // Tiêm cấu hình OIDC tĩnh (khóa công khai RSA) để không cần gọi mạng tới Keycloak thật.
        builder.Services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
        {
            var configuration = new OpenIdConnectConfiguration { Issuer = Authority };
            configuration.SigningKeys.Add(new RsaSecurityKey(rsa) { KeyId = KeyId });
            options.Configuration = configuration;
            options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(configuration);
        });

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

    private static string CreateToken(
        RSA rsa,
        string[]? realmRoles = null,
        (string Client, string[] Roles)? clientRoles = null)
    {
        var key = new RsaSecurityKey(rsa) { KeyId = KeyId };
        var credentials = new SigningCredentials(key, SecurityAlgorithms.RsaSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, "keycloak-subject"),
            new("preferred_username", "keycloak-user")
        };

        if (realmRoles is not null)
        {
            var rolesJson = "[" + string.Join(",", realmRoles.Select(role => $"\"{role}\"")) + "]";
            claims.Add(new Claim("realm_access", $"{{\"roles\":{rolesJson}}}", JsonClaimValueTypes.Json));
        }

        if (clientRoles is { } client)
        {
            var rolesJson = "[" + string.Join(",", client.Roles.Select(role => $"\"{role}\"")) + "]";
            claims.Add(new Claim(
                "resource_access",
                $"{{\"{client.Client}\":{{\"roles\":{rolesJson}}}}}",
                JsonClaimValueTypes.Json));
        }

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
}
