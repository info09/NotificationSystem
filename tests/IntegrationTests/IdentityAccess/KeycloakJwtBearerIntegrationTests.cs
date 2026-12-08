using IdentityAccess.Presentation;
using IntegrationTests.Keycloak;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace IntegrationTests.IdentityAccess;

/// <summary>
/// Integration test xác thực token do Keycloak THẬT phát (Testcontainers, ST-P14-09): validate RS256
/// qua JWKS của realm, đúng issuer/audience, kiểm hạn; từ chối HS256 và token không do Keycloak ký
/// (sai issuer/audience/hết hạn) ⇒ 401 (DEC-010/DEC-025, FR-23). Token hợp lệ lấy trực tiếp từ realm
/// test qua password grant; các token âm được tự ký bằng khóa NGOÀI Keycloak nên JWKS từ chối.
/// </summary>
[Collection(KeycloakCollection.Name)]
public sealed class KeycloakJwtBearerIntegrationTests
{
    private readonly KeycloakTestcontainerFixture _keycloak;

    public KeycloakJwtBearerIntegrationTests(KeycloakTestcontainerFixture keycloak)
    {
        _keycloak = keycloak;
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_ReturnsUnauthorizedProblemDetails()
    {
        await using var app = await CreateTestAppAsync();
        using var client = app.GetTestClient();

        var response = await client.GetAsync("/protected");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(StatusCodes.Status401Unauthorized, problem!.Status);
        Assert.Equal("Unauthorized", problem.Title);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithValidKeycloakToken_ReturnsOk()
    {
        var token = await _keycloak.GetPasswordTokenAsync(
            KeycloakTestcontainerFixture.SysAdminUsername,
            KeycloakTestcontainerFixture.SysAdminPassword);

        await using var app = await CreateTestAppAsync();
        using var client = app.GetTestClient();
        using var request = BuildRequest(token);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithWrongIssuer_ReturnsUnauthorized()
    {
        using var rsa = RSA.Create(2048);
        await using var app = await CreateTestAppAsync();
        using var client = app.GetTestClient();
        using var request = BuildRequest(CreateForeignRs256Token(
            rsa, "https://evil.test/realms/other", KeycloakTestcontainerFixture.ApiAudience, DateTime.UtcNow.AddMinutes(10)));

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithWrongAudience_ReturnsUnauthorized()
    {
        using var rsa = RSA.Create(2048);
        await using var app = await CreateTestAppAsync();
        using var client = app.GetTestClient();
        using var request = BuildRequest(CreateForeignRs256Token(
            rsa, _keycloak.Authority, "wrong-audience", DateTime.UtcNow.AddMinutes(10)));

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithExpiredToken_ReturnsUnauthorized()
    {
        using var rsa = RSA.Create(2048);
        await using var app = await CreateTestAppAsync();
        using var client = app.GetTestClient();
        using var request = BuildRequest(CreateForeignRs256Token(
            rsa, _keycloak.Authority, KeycloakTestcontainerFixture.ApiAudience, DateTime.UtcNow.AddMinutes(-10)));

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithHs256Token_IsRejected()
    {
        await using var app = await CreateTestAppAsync();
        using var client = app.GetTestClient();
        using var request = BuildRequest(CreateHs256Token(
            _keycloak.Authority, KeycloakTestcontainerFixture.ApiAudience));

        var response = await client.SendAsync(request);

        // Chế độ Keycloak chỉ chấp nhận RS256; token HS256 (dù đúng issuer/audience) bị từ chối.
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static HttpRequestMessage BuildRequest(string token)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/protected");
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
            // Trỏ thẳng tới Keycloak thật trong container: JwtBearer tự lấy OIDC metadata + JWKS.
            ["Keycloak:Authority"] = _keycloak.Authority,
            ["Keycloak:Audience"] = KeycloakTestcontainerFixture.ApiAudience,
            ["Keycloak:RequireHttpsMetadata"] = "false"
        });

        builder.Services.AddIdentityAccessJwtBearerAuthentication(builder.Configuration);
        builder.Services.AddAuthorization();

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapGet("/protected", () => Results.Ok(new { status = "ok" }))
            .RequireAuthorization();

        await app.StartAsync();
        return app;
    }

    private static string CreateForeignRs256Token(RSA rsa, string issuer, string audience, DateTime expires)
    {
        // Khóa RSA tự sinh, KHÔNG nằm trong JWKS của Keycloak ⇒ chữ ký không hợp lệ với realm thật.
        var key = new RsaSecurityKey(rsa) { KeyId = "foreign-rsa-key" };
        var credentials = new SigningCredentials(key, SecurityAlgorithms.RsaSha256);
        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, "keycloak-subject"),
                new Claim("preferred_username", "keycloak-user")
            ],
            notBefore: expires.AddMinutes(-30),
            expires: expires,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static string CreateHs256Token(string issuer, string audience)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("hs256-attacker-key-min-32-chars-00000001"));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: [new Claim(JwtRegisteredClaimNames.Sub, "keycloak-subject")],
            expires: DateTime.UtcNow.AddMinutes(10),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
