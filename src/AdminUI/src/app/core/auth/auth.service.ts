import { Injectable, inject } from '@angular/core';
import { OidcSecurityService } from 'angular-auth-oidc-client';
import { BehaviorSubject, Observable, map, switchMap, of, tap } from 'rxjs';
import { BusinessRole, extractBusinessRoles } from './keycloak-roles';

/**
 * Facade xác thực AdminUI trên nền OIDC (Keycloak) — DEC-010/DEC-014.
 * Bọc {@link OidcSecurityService}: khởi tạo phiên (xử lý callback), đăng nhập (redirect OIDC),
 * đăng xuất (end-session), và cung cấp vai trò nghiệp vụ (RBAC) từ access token của Keycloak.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly oidc = inject(OidcSecurityService);
  private readonly rolesSubject = new BehaviorSubject<BusinessRole[]>([]);

  /** Vai trò nghiệp vụ hiện tại (cập nhật theo trạng thái xác thực/làm mới token). */
  readonly roles$ = this.rolesSubject.asObservable();

  /** Trạng thái đã xác thực hay chưa. */
  readonly isAuthenticated$: Observable<boolean> = this.oidc.isAuthenticated$.pipe(
    map((result) => result.isAuthenticated)
  );

  /**
   * Khởi tạo phiên khi nạp ứng dụng: xử lý callback OIDC (nếu có), nạp lại phiên và vai trò.
   * Gọi một lần lúc bootstrap (APP_INITIALIZER).
   */
  initialize(): Observable<boolean> {
    return this.oidc.checkAuth().pipe(
      switchMap((result) =>
        result.isAuthenticated ? this.refreshRoles().pipe(map(() => true)) : of(false)
      ),
      tap({
        next: (isAuthenticated) => {
          if (!isAuthenticated) {
            this.rolesSubject.next([]);
          }
        }
      })
    );
  }

  /** Bắt đầu đăng nhập: chuyển hướng tới trang đăng nhập Keycloak (Authorization Code + PKCE). */
  login(): void {
    this.oidc.authorize();
  }

  /** Đăng xuất: end-session với Keycloak rồi dọn phiên cục bộ. */
  logout(): void {
    this.oidc.logoff().subscribe(() => this.rolesSubject.next([]));
  }

  /** Access token hiện tại (rỗng nếu chưa xác thực). */
  getAccessToken(): Observable<string> {
    return this.oidc.getAccessToken();
  }

  getRolesSnapshot(): BusinessRole[] {
    return this.rolesSubject.value;
  }

  hasRole(role: string): boolean {
    return this.rolesSubject.value.some((item) => item === role);
  }

  isSystemAdministrator(): boolean {
    return this.hasRole('SystemAdministrator');
  }

  /** Nạp lại vai trò nghiệp vụ từ payload access token của Keycloak. */
  private refreshRoles(): Observable<BusinessRole[]> {
    return this.oidc.getPayloadFromAccessToken().pipe(
      map((payload) => extractBusinessRoles(payload)),
      tap((roles) => this.rolesSubject.next(roles))
    );
  }
}
