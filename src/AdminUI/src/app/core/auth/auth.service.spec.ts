import { TestBed } from '@angular/core/testing';
import { LoginResponse, OidcSecurityService } from 'angular-auth-oidc-client';
import { of } from 'rxjs';
import { AuthService } from './auth.service';

describe('AuthService (OIDC facade)', () => {
  let oidc: jasmine.SpyObj<OidcSecurityService>;

  function configure(isAuthenticated: boolean, payload: unknown): AuthService {
    oidc = jasmine.createSpyObj<OidcSecurityService>('OidcSecurityService', [
      'checkAuth',
      'authorize',
      'logoff',
      'getAccessToken',
      'getPayloadFromAccessToken'
    ]);
    // isAuthenticated$ is a getter — define it on the spy object.
    Object.defineProperty(oidc, 'isAuthenticated$', {
      value: of({ isAuthenticated, allConfigsAuthenticated: [] })
    });
    oidc.checkAuth.and.returnValue(
      of({ isAuthenticated, accessToken: 'token', userData: null } as unknown as LoginResponse)
    );
    oidc.getPayloadFromAccessToken.and.returnValue(of(payload));
    oidc.logoff.and.returnValue(of(null));

    TestBed.configureTestingModule({
      providers: [AuthService, { provide: OidcSecurityService, useValue: oidc }]
    });
    return TestBed.inject(AuthService);
  }

  it('initialize() loads business roles when authenticated', (done) => {
    const service = configure(true, { realm_access: { roles: ['SystemAdministrator'] } });
    service.initialize().subscribe((isAuthenticated) => {
      expect(isAuthenticated).toBeTrue();
      expect(service.getRolesSnapshot()).toEqual(['SystemAdministrator']);
      expect(service.isSystemAdministrator()).toBeTrue();
      done();
    });
  });

  it('initialize() clears roles when not authenticated', (done) => {
    const service = configure(false, {});
    service.initialize().subscribe((isAuthenticated) => {
      expect(isAuthenticated).toBeFalse();
      expect(service.getRolesSnapshot()).toEqual([]);
      done();
    });
  });

  it('login() delegates to OIDC authorize (redirect)', () => {
    const service = configure(false, {});
    service.login();
    expect(oidc.authorize).toHaveBeenCalled();
  });

  it('logout() delegates to OIDC end-session and clears roles', () => {
    const service = configure(true, { realm_access: { roles: ['SystemAdministrator'] } });
    service.initialize().subscribe();
    service.logout();
    expect(oidc.logoff).toHaveBeenCalled();
    expect(service.getRolesSnapshot()).toEqual([]);
  });

  it('isSystemAdministrator() is false for operator-only token', (done) => {
    const service = configure(true, { realm_access: { roles: ['BusinessOperator'] } });
    service.initialize().subscribe(() => {
      expect(service.isSystemAdministrator()).toBeFalse();
      expect(service.hasRole('BusinessOperator')).toBeTrue();
      done();
    });
  });
});
