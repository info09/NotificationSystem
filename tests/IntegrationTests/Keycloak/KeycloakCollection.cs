namespace IntegrationTests.Keycloak;

/// <summary>
/// Collection fixture để Keycloak container (ST-P14-09) khởi động một lần cho cả assembly
/// IntegrationTests, dùng chung giữa các test auth "thật" (validate token, RBAC, client credentials).
/// </summary>
[CollectionDefinition(Name)]
public sealed class KeycloakCollection : ICollectionFixture<KeycloakTestcontainerFixture>
{
    public const string Name = "Keycloak";
}
