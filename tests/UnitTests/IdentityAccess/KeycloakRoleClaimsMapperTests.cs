using System.Security.Claims;
using IdentityAccess.Domain;
using IdentityAccess.Infrastructure.Security;

namespace UnitTests.IdentityAccess;

/// <summary>
/// Unit test ánh xạ realm/client roles của Keycloak → vai trò nghiệp vụ RBAC (FR-24, DEC-013).
/// </summary>
public sealed class KeycloakRoleClaimsMapperTests
{
    private const string RealmAccess = "realm_access";
    private const string ResourceAccess = "resource_access";

    private static ClaimsPrincipal PrincipalWith(params Claim[] claims)
    {
        return new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "TestKeycloak"));
    }

    [Fact]
    public void ExtractBusinessRoles_FromRealmAccess_MapsKnownRoles()
    {
        var principal = PrincipalWith(
            new Claim(RealmAccess, """{"roles":["SystemAdministrator","BusinessOperator"]}"""));

        var roles = KeycloakRoleClaimsMapper.ExtractBusinessRoles(principal);

        Assert.Contains(RbacRoles.SystemAdministrator, roles);
        Assert.Contains(RbacRoles.BusinessOperator, roles);
        Assert.Equal(2, roles.Count);
    }

    [Fact]
    public void ExtractBusinessRoles_FromResourceAccess_MapsClientRoles()
    {
        var principal = PrincipalWith(
            new Claim(ResourceAccess, """{"integration-client":{"roles":["IntegrationClient"]},"account":{"roles":["view-profile"]}}"""));

        var roles = KeycloakRoleClaimsMapper.ExtractBusinessRoles(principal);

        Assert.Equal(new[] { RbacRoles.IntegrationClient }, roles);
    }

    [Fact]
    public void ExtractBusinessRoles_FromServiceAccountRealmRole_MapsIntegrationClientOnly()
    {
        // Token client credentials (Service Account của integration-client) mang vai trò nghiệp vụ
        // ở realm_access kèm các role mặc định của Keycloak (ST-P14-06, FR-22).
        var principal = PrincipalWith(
            new Claim(RealmAccess, """{"roles":["IntegrationClient","offline_access","uma_authorization"]}"""));

        var roles = KeycloakRoleClaimsMapper.ExtractBusinessRoles(principal);

        Assert.Equal(new[] { RbacRoles.IntegrationClient }, roles);
    }

    [Fact]
    public void ExtractBusinessRoles_IgnoresUnknownKeycloakDefaultRoles()
    {
        var principal = PrincipalWith(
            new Claim(RealmAccess, """{"roles":["offline_access","uma_authorization","default-roles-notification-system"]}"""));

        var roles = KeycloakRoleClaimsMapper.ExtractBusinessRoles(principal);

        Assert.Empty(roles);
    }

    [Fact]
    public void ExtractBusinessRoles_MergesRealmAndClientRolesWithoutDuplicates()
    {
        var principal = PrincipalWith(
            new Claim(RealmAccess, """{"roles":["SystemAdministrator"]}"""),
            new Claim(ResourceAccess, """{"integration-client":{"roles":["IntegrationClient","SystemAdministrator"]}}"""));

        var roles = KeycloakRoleClaimsMapper.ExtractBusinessRoles(principal);

        Assert.Equal(
            new HashSet<string> { RbacRoles.SystemAdministrator, RbacRoles.IntegrationClient },
            new HashSet<string>(roles));
    }

    [Fact]
    public void ExtractBusinessRoles_WhenClaimNotValidJson_ReturnsEmptyWithoutThrowing()
    {
        var principal = PrincipalWith(new Claim(RealmAccess, "not-json"));

        var roles = KeycloakRoleClaimsMapper.ExtractBusinessRoles(principal);

        Assert.Empty(roles);
    }

    [Fact]
    public void ExtractBusinessRoles_WhenNoRoleClaims_ReturnsEmpty()
    {
        var principal = PrincipalWith(new Claim(ClaimTypes.NameIdentifier, "subject-123"));

        var roles = KeycloakRoleClaimsMapper.ExtractBusinessRoles(principal);

        Assert.Empty(roles);
    }

    [Fact]
    public void ApplyRoleClaims_AddsRoleClaims_SoIsInRoleSucceeds()
    {
        var identity = new ClaimsIdentity(
            [new Claim(RealmAccess, """{"roles":["SystemAdministrator"]}""")],
            authenticationType: "TestKeycloak");

        KeycloakRoleClaimsMapper.ApplyRoleClaims(identity);

        var principal = new ClaimsPrincipal(identity);
        Assert.True(principal.IsInRole(RbacRoles.SystemAdministrator));
        Assert.False(principal.IsInRole(RbacRoles.BusinessOperator));
    }

    [Fact]
    public void ApplyRoleClaims_DoesNotDuplicateExistingRoleClaim()
    {
        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.Role, RbacRoles.SystemAdministrator),
                new Claim(RealmAccess, """{"roles":["SystemAdministrator"]}""")
            ],
            authenticationType: "TestKeycloak",
            nameType: ClaimTypes.Name,
            roleType: ClaimTypes.Role);

        KeycloakRoleClaimsMapper.ApplyRoleClaims(identity);

        Assert.Single(identity.FindAll(ClaimTypes.Role), claim => claim.Value == RbacRoles.SystemAdministrator);
    }
}
