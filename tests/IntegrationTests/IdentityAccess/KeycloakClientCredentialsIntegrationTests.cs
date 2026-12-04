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
/// Integration test luồng <c>IntegrationClient</c> lấy <c>JwtBearer</c> qua OAuth2 client credentials
/// (Service Account) của Keycloak (ST-P14-06, FR-22). Token do Service Account phát mang vai trò nghiệp vụ
/// <c>IntegrationClient</c> ở <c>realm_access</c> và đúng audience; API phải cho phép endpoint yêu cầu
/// policy <see cref="RbacPolicies.IntegrationClient"/> và từ chối vai trò khác/không có token.
/// Tự chứa: tiêm khóa RSA tĩnh thay cho gọi mạng tới Keycloak thật (test Keycloak thật thuộc ST-P14-09).
/// </summary>
public sealed class KeycloakClientCredentialsIntegrationTests
{
    private const string Authority = "https://idp.test/realms/notification-system";
    private const string Audience = "notification-system-api";
    private const string KeyId = "test-rsa-key";

    [Fact]
    public async Task IntegrationClientEndpoint_WithServiceAccountIntegrationClientToken_ReturnsOk()
    {
        using var rsa = RSA.Create(2048);
        await using var app = await CreateTestAppAsync(rsa);
        using var client = app.GetTestClient();
        using var request = BuildRequest("/integration-client-only", CreateClientCredentialsToken(rsa, RbacRoles.IntegrationClient));

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task IntegrationClientEndpoint_WithBusinessOperatorToken_ReturnsForbidden()
    {
        using var rsa = RSA.Create(2048);
        await using var app = await CreateTestAppAsync(rsa);
        using var client = app.GetTestClient();
        using var request = BuildRequest("/integration-client-only", CreateClientCredentialsToken(rsa, RbacRoles.BusinessOperator));

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task IntegrationClientEndpoint_WithoutToken_ReturnsUnauthorized()
    {
        using var rsa = RSA.Create(2048);
        await using var app = await CreateTestAppAsync(rsa);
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

        app.MapGet("/integration-client-only", () => Results.Ok(new { status = "ok" }))
            .RequireAuthorization(RbacPolicies.IntegrationClient);

        await app.StartAsync();
        return app;
    }

    /// <summary>
    /// Dựng access token dạng client credentials của Service Account Keycloak: không có người dùng cuối
    /// (<c>sub</c> là service account, có <c>azp</c>/không có <c>preferred_username</c>), vai trò nghiệp vụ nằm ở
    /// <c>realm_access.roles</c>, đúng audience của API.
    /// </summary>
    private static string CreateClientCredentialsToken(RSA rsa, string realmRole)
    {
        var key = new RsaSecurityKey(rsa) { KeyId = KeyId };
        var credentials = new SigningCredentials(key, SecurityAlgorithms.RsaSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, "b1a2c3d4-service-account-integration-client"),
            new("azp", "integration-client"),
            new("realm_access", $"{{\"roles\":[\"{realmRole}\",\"offline_access\",\"uma_authorization\"]}}", JsonClaimValueTypes.Json)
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
}
