using System.Security.Claims;
using System.Text.Json;
using IdentityAccess.Domain;

namespace IdentityAccess.Infrastructure.Security;

/// <summary>
/// Ánh xạ realm/client roles trong token do Keycloak phát sang vai trò nghiệp vụ RBAC
/// (<c>SystemAdministrator</c>/<c>BusinessOperator</c>/<c>IntegrationClient</c>) dưới dạng claim
/// <see cref="ClaimsIdentity.RoleClaimType"/>, để RBAC hiện có (dựa trên <c>IsInRole</c>) hoạt động
/// không đổi khi nguồn identity/roles chuyển sang Keycloak (FR-24, DEC-010/DEC-013).
/// </summary>
/// <remarks>
/// Token Keycloak chứa vai trò ở hai nơi: <c>realm_access.roles</c> (realm roles) và
/// <c>resource_access.&lt;client&gt;.roles</c> (client roles). Chỉ các tên khớp đúng
/// <see cref="RbacRoles.All"/> mới được chấp nhận (bỏ qua các role mặc định của Keycloak như
/// <c>offline_access</c>, <c>uma_authorization</c>, roles của client <c>account</c>, v.v.).
/// </remarks>
public static class KeycloakRoleClaimsMapper
{
    /// <summary>Tên claim chứa realm roles trong token Keycloak.</summary>
    internal const string RealmAccessClaimType = "realm_access";

    /// <summary>Tên claim chứa client roles (theo từng client) trong token Keycloak.</summary>
    internal const string ResourceAccessClaimType = "resource_access";

    private const string RolesPropertyName = "roles";

    /// <summary>
    /// Trích tập vai trò nghiệp vụ hợp lệ (khớp <see cref="RbacRoles.All"/>) từ <c>realm_access</c>
    /// và <c>resource_access</c> của token Keycloak.
    /// </summary>
    /// <param name="principal">Chủ thể đã xác thực từ token Keycloak.</param>
    /// <returns>Tập vai trò nghiệp vụ (không trùng); rỗng nếu không có role hợp lệ.</returns>
    public static IReadOnlyCollection<string> ExtractBusinessRoles(ClaimsPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);

        var roles = new HashSet<string>(StringComparer.Ordinal);

        foreach (var claim in principal.FindAll(RealmAccessClaimType))
        {
            CollectRolesFromRealmAccess(claim.Value, roles);
        }

        foreach (var claim in principal.FindAll(ResourceAccessClaimType))
        {
            CollectRolesFromResourceAccess(claim.Value, roles);
        }

        return roles;
    }

    /// <summary>
    /// Thêm claim vai trò (<see cref="ClaimsIdentity.RoleClaimType"/>) cho mỗi vai trò nghiệp vụ
    /// trích được từ token Keycloak, bỏ qua vai trò identity đã có để tránh trùng.
    /// </summary>
    /// <param name="identity">Danh tính đã xác thực sẽ được bổ sung claim vai trò.</param>
    public static void ApplyRoleClaims(ClaimsIdentity identity)
    {
        ArgumentNullException.ThrowIfNull(identity);

        foreach (var role in ExtractBusinessRoles(new ClaimsPrincipal(identity)))
        {
            if (!identity.HasClaim(identity.RoleClaimType, role))
            {
                identity.AddClaim(new Claim(identity.RoleClaimType, role));
            }
        }
    }

    private static void CollectRolesFromRealmAccess(string? json, ISet<string> target)
    {
        // realm_access: { "roles": ["SystemAdministrator", ...] }
        if (string.IsNullOrWhiteSpace(json))
        {
            return;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            AddRolesFromContainer(document.RootElement, target);
        }
        catch (JsonException)
        {
            // Claim không phải JSON hợp lệ → bỏ qua, không cấp quyền (fail-safe).
        }
    }

    private static void CollectRolesFromResourceAccess(string? json, ISet<string> target)
    {
        // resource_access: { "<client>": { "roles": [...] }, ... }
        if (string.IsNullOrWhiteSpace(json))
        {
            return;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return;
            }

            foreach (var client in document.RootElement.EnumerateObject())
            {
                AddRolesFromContainer(client.Value, target);
            }
        }
        catch (JsonException)
        {
            // Claim không phải JSON hợp lệ → bỏ qua, không cấp quyền (fail-safe).
        }
    }

    private static void AddRolesFromContainer(JsonElement container, ISet<string> target)
    {
        if (container.ValueKind != JsonValueKind.Object
            || !container.TryGetProperty(RolesPropertyName, out var rolesElement)
            || rolesElement.ValueKind != JsonValueKind.Array)
        {
            return;
        }

        foreach (var roleElement in rolesElement.EnumerateArray())
        {
            if (roleElement.ValueKind != JsonValueKind.String)
            {
                continue;
            }

            var role = roleElement.GetString();
            if (!string.IsNullOrWhiteSpace(role) && RbacRoles.All.Contains(role))
            {
                target.Add(role);
            }
        }
    }
}
