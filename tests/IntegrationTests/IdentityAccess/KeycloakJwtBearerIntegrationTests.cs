using IdentityAccess.Presentation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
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
/// Integration test xác thực token do Keycloak phát: validate RS256 qua khóa công khai (JWKS),
/// đúng issuer/audience, kiểm tra hạn; từ chối HS256 và token sai issuer/audience (DEC-010/DEC-012, FR-23).
/// Tự chứa: tiêm sẵn khóa RSA vào cấu hình JwtBearer thay cho việc gọi mạng tới Keycloak thật
/// (test tích hợp với Keycloak thật thuộc ST-P14-09).
/// </summary>
public sealed class KeycloakJwtBearerIntegrationTests
{
    private const string Authority = "https://idp.test/realms/notification-system";
    private const string Audience = "notification-system-api";
    private const string KeyId = "test-rsa-key";

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_ReturnsUnauthorizedProblemDetails()
    {
        using var rsa = RSA.Create(2048);
        await using var app = await CreateTestAppAsync(rsa);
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
    public async Task ProtectedEndpoint_WithValidRs256Token_ReturnsOk()
    {
        using var rsa = RSA.Create(2048);
        await using var app = await CreateTestAppAsync(rsa);
        using var client = app.GetTestClient();
        using var request = BuildRequest(CreateRs256Token(rsa, Authority, Audience, DateTime.UtcNow.AddMinutes(10)));

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithWrongIssuer_ReturnsUnauthorized()
    {
        using var rsa = RSA.Create(2048);
        await using var app = await CreateTestAppAsync(rsa);
        using var client = app.GetTestClient();
        using var request = BuildRequest(CreateRs256Token(rsa, "https://evil.test/realms/other", Audience, DateTime.UtcNow.AddMinutes(10)));

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithWrongAudience_ReturnsUnauthorized()
    {
        using var rsa = RSA.Create(2048);
        await using var app = await CreateTestAppAsync(rsa);
        using var client = app.GetTestClient();
        using var request = BuildRequest(CreateRs256Token(rsa, Authority, "wrong-audience", DateTime.UtcNow.AddMinutes(10)));

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithExpiredToken_ReturnsUnauthorized()
    {
        using var rsa = RSA.Create(2048);
        await using var app = await CreateTestAppAsync(rsa);
        using var client = app.GetTestClient();
        using var request = BuildRequest(CreateRs256Token(rsa, Authority, Audience, DateTime.UtcNow.AddMinutes(-10)));

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithHs256Token_IsRejected()
    {
        using var rsa = RSA.Create(2048);
        await using var app = await CreateTestAppAsync(rsa);
        using var client = app.GetTestClient();
        using var request = BuildRequest(CreateHs256Token(Authority, Audience));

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
        builder.Services.AddAuthorization();

        // Tiêm cấu hình OIDC tĩnh (khóa công khai RSA) để không cần gọi mạng tới Keycloak thật.
        // Dùng StaticConfigurationManager để ghi đè ConfigurationManager mà JwtBearer tự tạo từ Authority.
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

        app.MapGet("/protected", () => Results.Ok(new { status = "ok" }))
            .RequireAuthorization();

        await app.StartAsync();
        return app;
    }

    private static string CreateRs256Token(RSA rsa, string issuer, string audience, DateTime expires)
    {
        var key = new RsaSecurityKey(rsa) { KeyId = KeyId };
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
