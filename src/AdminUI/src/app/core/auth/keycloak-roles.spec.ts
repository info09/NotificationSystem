import { extractBusinessRoles } from './keycloak-roles';

describe('extractBusinessRoles', () => {
  it('maps realm_access roles to known business roles', () => {
    const roles = extractBusinessRoles({ realm_access: { roles: ['SystemAdministrator', 'BusinessOperator'] } });
    expect(roles).toEqual(['SystemAdministrator', 'BusinessOperator']);
  });

  it('maps resource_access client roles and ignores unknown ones', () => {
    const roles = extractBusinessRoles({
      resource_access: {
        'integration-client': { roles: ['IntegrationClient'] },
        account: { roles: ['view-profile'] }
      }
    });
    expect(roles).toEqual(['IntegrationClient']);
  });

  it('ignores Keycloak default realm roles', () => {
    const roles = extractBusinessRoles({
      realm_access: { roles: ['offline_access', 'uma_authorization', 'default-roles-notification-system'] }
    });
    expect(roles).toEqual([]);
  });

  it('merges realm and client roles without duplicates', () => {
    const roles = extractBusinessRoles({
      realm_access: { roles: ['SystemAdministrator'] },
      resource_access: { 'integration-client': { roles: ['IntegrationClient', 'SystemAdministrator'] } }
    });
    expect(roles.sort()).toEqual(['IntegrationClient', 'SystemAdministrator']);
  });

  it('returns empty for null/invalid payload', () => {
    expect(extractBusinessRoles(null)).toEqual([]);
    expect(extractBusinessRoles('nope')).toEqual([]);
    expect(extractBusinessRoles({ realm_access: { roles: 'not-array' } })).toEqual([]);
  });
});
