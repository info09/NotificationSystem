using System.Net.Http.Json;
using System.Text.Json.Serialization;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;

namespace IntegrationTests.Keycloak;

/// <summary>
/// Fixture khởi động một Keycloak thật bằng Testcontainers để kiểm thử auth "đầu-cuối" (ST-P14-09):
/// validate token RS256/JWKS, ánh xạ RBAC, client credentials (service account), đăng nhập OIDC
/// (password grant qua client test <c>test-cli</c>), và lấy <c>sub</c> của EndUser để liên kết
/// EndUserProfile. Nạp sẵn realm test từ <c>Keycloak/test-realm.json</c> (EmbeddedResource).
/// Khởi động một lần cho mỗi assembly qua collection fixture (xem <see cref="KeycloakCollection"/>).
/// </summary>
public sealed class KeycloakTestcontainerFixture : IAsyncLifetime
{
    public const string RealmName = "notification-system";

    public const string IntegrationClientId = "integration-client";

    // Secret test giả, chỉ dùng cho realm test cục bộ (không phải secret môi trường thật).
    public const string IntegrationClientSecret = "test-integration-client-secret";

    public const string TestCliClientId = "test-cli";

    public const string ApiAudience = "notification-system-api";

    public const string SysAdminUsername = "sysadmin";
    public const string SysAdminPassword = "Test-sysadmin-pass-1";

    public const string OperatorUsername = "operator";
    public const string OperatorPassword = "Test-operator-pass-1";

    public const string EndUserUsername = "enduser";
    public const string EndUserPassword = "Test-enduser-pass-1";

    /// <summary>Subject (sub) cố định của EndUser trong realm test — dùng liên kết EndUserProfile (DEC-005).</summary>
    public const string EndUserSubject = "11111111-1111-1111-1111-111111111111";

    private const ushort KeycloakHttpPort = 8080;

    private readonly IContainer _container = new ContainerBuilder()
        .WithImage("quay.io/keycloak/keycloak:26.1")
        .WithEnvironment("KC_BOOTSTRAP_ADMIN_USERNAME", "admin")
        .WithEnvironment("KC_BOOTSTRAP_ADMIN_PASSWORD", "admin")
        .WithEnvironment("KC_HEALTH_ENABLED", "true")
        .WithEnvironment("KC_HOSTNAME_STRICT", "false")
        .WithResourceMapping(
            ReadEmbeddedRealmJson(),
            "/opt/keycloak/data/import/test-realm.json")
        // Tắt feature "organization" (Keycloak 26.1): tránh lỗi "Session not bound to a realm"
        // khi setup service account lúc import realm (InfinispanOrganizationProvider). Test không dùng Organizations.
        .WithCommand("start-dev", "--import-realm", "--features-disabled=organization")
        .WithPortBinding(KeycloakHttpPort, assignRandomHostPort: true)
        .WithWaitStrategy(Wait.ForUnixContainer()
            .UntilHttpRequestIsSucceeded(request => request
                .ForPort(KeycloakHttpPort)
                .ForPath($"/realms/{RealmName}/.well-known/openid-configuration")))
        .Build();

    private HttpClient _httpClient = null!;

    /// <summary>Authority/issuer của realm test (ví dụ http://127.0.0.1:32768/realms/notification-system).</summary>
    public string Authority { get; private set; } = null!;

    /// <summary>Địa chỉ gốc Keycloak (không gồm realm).</summary>
    public string BaseUrl { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        BaseUrl = $"http://{_container.Hostname}:{_container.GetMappedPublicPort(KeycloakHttpPort)}";
        Authority = $"{BaseUrl}/realms/{RealmName}";
        _httpClient = new HttpClient();
    }

    public async Task DisposeAsync()
    {
        _httpClient?.Dispose();
        await _container.DisposeAsync();
    }

    /// <summary>Lấy access token qua OAuth2 client credentials (service account của integration-client).</summary>
    public Task<string> GetClientCredentialsTokenAsync() =>
        RequestAccessTokenAsync(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = IntegrationClientId,
            ["client_secret"] = IntegrationClientSecret
        });

    /// <summary>Lấy access token của một user qua password grant (client công khai test-cli).</summary>
    public Task<string> GetPasswordTokenAsync(string username, string password) =>
        RequestAccessTokenAsync(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["client_id"] = TestCliClientId,
            ["username"] = username,
            ["password"] = password,
            ["scope"] = "openid"
        });

    private async Task<string> RequestAccessTokenAsync(IDictionary<string, string> form)
    {
        using var content = new FormUrlEncodedContent(form);
        using var response = await _httpClient.PostAsync(
            $"{Authority}/protocol/openid-connect/token", content);
        response.EnsureSuccessStatusCode();

        var payload = await response.Content.ReadFromJsonAsync<TokenResponse>();
        if (payload is null || string.IsNullOrEmpty(payload.AccessToken))
        {
            throw new InvalidOperationException("Keycloak không trả access_token.");
        }

        return payload.AccessToken;
    }

    private static byte[] ReadEmbeddedRealmJson()
    {
        var assembly = typeof(KeycloakTestcontainerFixture).Assembly;
        var resourceName = Array.Find(
            assembly.GetManifestResourceNames(),
            name => name.EndsWith("test-realm.json", StringComparison.Ordinal))
            ?? throw new InvalidOperationException(
                "Không tìm thấy embedded resource test-realm.json trong assembly IntegrationTests.");

        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Không mở được resource stream '{resourceName}'.");
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }

    private sealed record TokenResponse(
        [property: JsonPropertyName("access_token")] string AccessToken);
}
