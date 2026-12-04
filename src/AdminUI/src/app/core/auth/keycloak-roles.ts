/**
 * Vai trò nghiệp vụ RBAC (khớp `docs/domain-glossary.md` và backend `RbacRoles`).
 */
export const BUSINESS_ROLES = ['SystemAdministrator', 'BusinessOperator', 'IntegrationClient'] as const;

export type BusinessRole = (typeof BUSINESS_ROLES)[number];

/**
 * Trích vai trò nghiệp vụ từ payload access token do Keycloak phát: đọc `realm_access.roles`
 * và `resource_access.<client>.roles`, chỉ giữ tên khớp đúng {@link BUSINESS_ROLES} (bỏ qua
 * role mặc định của Keycloak như `offline_access`, roles client `account`...). Ánh xạ này phản
 * chiếu `KeycloakRoleClaimsMapper` phía API (DEC-013) để AdminUI hiển thị điều hướng theo RBAC.
 */
export function extractBusinessRoles(accessTokenPayload: unknown): BusinessRole[] {
  if (!accessTokenPayload || typeof accessTokenPayload !== 'object') {
    return [];
  }

  const payload = accessTokenPayload as Record<string, unknown>;
  const roles = new Set<string>();

  collectRoles(payload['realm_access'], roles);

  const resourceAccess = payload['resource_access'];
  if (resourceAccess && typeof resourceAccess === 'object') {
    for (const client of Object.values(resourceAccess as Record<string, unknown>)) {
      collectRoles(client, roles);
    }
  }

  return BUSINESS_ROLES.filter((role) => roles.has(role));
}

function collectRoles(container: unknown, target: Set<string>): void {
  if (!container || typeof container !== 'object') {
    return;
  }

  const roles = (container as Record<string, unknown>)['roles'];
  if (!Array.isArray(roles)) {
    return;
  }

  for (const role of roles) {
    if (typeof role === 'string' && role.trim()) {
      target.add(role);
    }
  }
}
