import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  CanActivateFn,
  Router,
  RouterStateSnapshot,
  UrlTree,
  provideRouter
} from '@angular/router';
import { Observable, firstValueFrom, isObservable, of } from 'rxjs';
import { authGuard } from './auth.guard';
import { AuthService } from './auth.service';
import { guestGuard } from './guest.guard';
import { systemAdminGuard } from './system-admin.guard';

type GuardResult = boolean | UrlTree;

function runGuard(guard: CanActivateFn): Promise<GuardResult> {
  const route = {} as ActivatedRouteSnapshot;
  const state = { url: '/' } as RouterStateSnapshot;
  const result = TestBed.runInInjectionContext(() => guard(route, state)) as
    | GuardResult
    | Observable<GuardResult>;
  return isObservable(result) ? firstValueFrom(result) : Promise.resolve(result);
}

describe('auth route guards', () => {
  let authServiceSpy: jasmine.SpyObj<AuthService>;
  let router: Router;

  function setup(isAuthenticated: boolean, isAdmin = false): void {
    authServiceSpy = jasmine.createSpyObj<AuthService>('AuthService', ['isSystemAdministrator']);
    authServiceSpy.isSystemAdministrator.and.returnValue(isAdmin);
    Object.defineProperty(authServiceSpy, 'isAuthenticated$', { value: of(isAuthenticated) });

    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AuthService, useValue: authServiceSpy }]
    });
    router = TestBed.inject(Router);
  }

  it('authGuard allows authenticated users', async () => {
    setup(true);
    expect(await runGuard(authGuard)).toBeTrue();
  });

  it('authGuard redirects anonymous users to /login', async () => {
    setup(false);
    const result = await runGuard(authGuard);
    expect(result).toEqual(router.createUrlTree(['/login']));
  });

  it('guestGuard redirects authenticated users to /dashboard', async () => {
    setup(true);
    const result = await runGuard(guestGuard);
    expect(result).toEqual(router.createUrlTree(['/dashboard']));
  });

  it('guestGuard allows anonymous users', async () => {
    setup(false);
    expect(await runGuard(guestGuard)).toBeTrue();
  });

  it('systemAdminGuard allows authenticated SystemAdministrator', async () => {
    setup(true, true);
    expect(await runGuard(systemAdminGuard)).toBeTrue();
  });

  it('systemAdminGuard redirects non-admin to /dashboard', async () => {
    setup(true, false);
    const result = await runGuard(systemAdminGuard);
    expect(result).toEqual(router.createUrlTree(['/dashboard']));
  });
});
