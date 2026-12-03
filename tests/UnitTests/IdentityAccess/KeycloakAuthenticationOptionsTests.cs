using IdentityAccess.Infrastructure.Security;
using Microsoft.Extensions.Configuration;

namespace UnitTests.IdentityAccess;

/// <summary>
/// Unit test cho đọc cấu hình xác thực Keycloak (DEC-010/DEC-012).
/// </summary>
public sealed class KeycloakAuthenticationOptionsTests
{
    private static IConfiguration BuildConfiguration(Dictionary<string, string?> values)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();
    }

    [Fact]
    public void FromConfiguration_WhenNoAuthority_ReturnsNull()
    {
        var configuration = BuildConfiguration(new Dictionary<string, string?>());

        var options = KeycloakAuthenticationOptions.FromConfiguration(configuration);

        Assert.Null(options);
    }

    [Fact]
    public void FromConfiguration_WithAuthorityOnly_DefaultsRequireHttpsTrueAndNullAudience()
    {
        var configuration = BuildConfiguration(new Dictionary<string, string?>
        {
            ["Keycloak:Authority"] = "https://idp.example/realms/notification-system"
        });

        var options = KeycloakAuthenticationOptions.FromConfiguration(configuration);

        Assert.NotNull(options);
        Assert.Equal("https://idp.example/realms/notification-system", options!.Authority);
        Assert.Null(options.Audience);
        Assert.Null(options.MetadataAddress);
        Assert.True(options.RequireHttpsMetadata);
    }

    [Fact]
    public void FromConfiguration_ParsesAudienceMetadataAndRequireHttpsFalse()
    {
        var configuration = BuildConfiguration(new Dictionary<string, string?>
        {
            ["Keycloak:Authority"] = "http://keycloak:8080/realms/notification-system",
            ["Keycloak:Audience"] = "notification-system-api",
            ["Keycloak:MetadataAddress"] = "http://keycloak:8080/realms/notification-system/.well-known/openid-configuration",
            ["Keycloak:RequireHttpsMetadata"] = "false"
        });

        var options = KeycloakAuthenticationOptions.FromConfiguration(configuration);

        Assert.NotNull(options);
        Assert.Equal("notification-system-api", options!.Audience);
        Assert.Equal("http://keycloak:8080/realms/notification-system/.well-known/openid-configuration", options.MetadataAddress);
        Assert.False(options.RequireHttpsMetadata);
    }

    [Fact]
    public void FromConfiguration_SupportsEnvStyleKeys()
    {
        var configuration = BuildConfiguration(new Dictionary<string, string?>
        {
            ["KEYCLOAK_AUTHORITY"] = "http://keycloak:8080/realms/notification-system",
            ["KEYCLOAK_AUDIENCE"] = "notification-system-api",
            ["KEYCLOAK_REQUIRE_HTTPS_METADATA"] = "false"
        });

        var options = KeycloakAuthenticationOptions.FromConfiguration(configuration);

        Assert.NotNull(options);
        Assert.Equal("http://keycloak:8080/realms/notification-system", options!.Authority);
        Assert.Equal("notification-system-api", options.Audience);
        Assert.False(options.RequireHttpsMetadata);
    }

    [Fact]
    public void FromConfiguration_WhenAuthorityWhitespace_ReturnsNull()
    {
        var configuration = BuildConfiguration(new Dictionary<string, string?>
        {
            ["Keycloak:Authority"] = "   "
        });

        var options = KeycloakAuthenticationOptions.FromConfiguration(configuration);

        Assert.Null(options);
    }
}
