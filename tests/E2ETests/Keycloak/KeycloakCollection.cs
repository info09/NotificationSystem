using IntegrationTests.Keycloak;

namespace E2ETests.Keycloak;

/// <summary>
/// Collection fixture riêng của assembly E2ETests, dùng chung lớp fixture
/// <see cref="KeycloakTestcontainerFixture"/> (định nghĩa trong IntegrationTests). CollectionDefinition
/// phải khai báo theo từng assembly nên E2ETests cần bản sao này; realm test được đọc từ embedded
/// resource trong assembly IntegrationTests, Keycloak khởi động một lần cho cả assembly E2ETests (ST-P14-09).
/// </summary>
[CollectionDefinition(Name)]
public sealed class KeycloakCollection : ICollectionFixture<KeycloakTestcontainerFixture>
{
    public const string Name = "Keycloak";
}
