import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { LoginComponent } from './login.component';

describe('LoginComponent (OIDC redirect)', () => {
  let authServiceSpy: jasmine.SpyObj<AuthService>;

  function createComponent(queryParams: Record<string, string>): ComponentFixture<LoginComponent> {
    authServiceSpy = jasmine.createSpyObj<AuthService>('AuthService', ['login']);

    TestBed.configureTestingModule({
      imports: [LoginComponent],
      providers: [
        provideNoopAnimations(),
        { provide: AuthService, useValue: authServiceSpy },
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { queryParamMap: convertToParamMap(queryParams) } }
        }
      ]
    });

    const fixture = TestBed.createComponent(LoginComponent);
    fixture.detectChanges();
    return fixture;
  }

  it('redirects to Keycloak login when there is no error param', () => {
    const fixture = createComponent({});
    expect(authServiceSpy.login).toHaveBeenCalled();
    expect(fixture.componentInstance.state).toBe('redirecting');
  });

  it('shows error state and does not auto-redirect on OIDC error', () => {
    const fixture = createComponent({ error: 'access_denied' });
    expect(authServiceSpy.login).not.toHaveBeenCalled();
    expect(fixture.componentInstance.state).toBe('error');
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Đăng nhập lại');
  });

  it('retry() restarts the OIDC login', () => {
    const fixture = createComponent({ error: 'access_denied' });
    fixture.componentInstance.retry();
    expect(authServiceSpy.login).toHaveBeenCalled();
    expect(fixture.componentInstance.state).toBe('redirecting');
  });
});
