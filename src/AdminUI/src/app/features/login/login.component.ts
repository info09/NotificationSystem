import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { ActivatedRoute } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';

type LoginViewState = 'redirecting' | 'error';

/**
 * Màn Đăng nhập AdminUI (OIDC qua Keycloak — DEC-010/DEC-014, FR-21).
 * Không còn form nhập credential nội bộ: tự chuyển hướng tới trang đăng nhập Keycloak
 * (Authorization Code + PKCE). Hiển thị trạng thái Loading (đang chuyển hướng) hoặc Error
 * (callback OIDC thất bại/không đủ quyền) kèm hành động đăng nhập lại (ux.md mục 3.1).
 */
@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, MatCardModule, MatButtonModule, MatProgressBarModule],
  template: `
    <main class="auth-page">
      <mat-card class="auth-card" aria-labelledby="login-title">
        <div class="auth-brand">
          <div class="brand-mark">NS</div>
          <div>
            <p class="brand-kicker">Notification System</p>
            <h1 id="login-title">Đăng nhập AdminUI</h1>
          </div>
        </div>

        <ng-container *ngIf="state === 'redirecting'">
          <p class="subtitle">Đang chuyển hướng đến trang đăng nhập Keycloak...</p>
          <mat-progress-bar mode="indeterminate" aria-label="Đang chuyển hướng đăng nhập"></mat-progress-bar>
        </ng-container>

        <ng-container *ngIf="state === 'error'">
          <div class="status status-error" role="alert">{{ errorMessage }}</div>
          <button mat-flat-button color="primary" type="button" (click)="retry()">Đăng nhập lại</button>
        </ng-container>
      </mat-card>
    </main>
  `,
  styles: [`
    .auth-page { min-height: 100vh; display: grid; place-items: center; padding: 24px; background: linear-gradient(180deg, #f8fafc 0%, #e2e8f0 100%); }
    .auth-card { width: 100%; max-width: 460px; padding: 32px; border-radius: 20px !important; border: 1px solid var(--app-border); box-shadow: 0 20px 40px rgba(15,23,42,0.08) !important; display: grid; gap: 16px; }
    .auth-brand { display: flex; gap: 14px; align-items: center; }
    .brand-mark { width: 44px; height: 44px; border-radius: 12px; display: grid; place-items: center; background: linear-gradient(135deg,#2563eb,#60a5fa); color:#fff; font-weight:700; }
    .brand-kicker { margin:0; font-size:12px; color:var(--app-muted); text-transform:uppercase; letter-spacing:.08em; }
    h1 { margin: 2px 0 0; font-size: 28px; line-height: 1.2; letter-spacing: -0.02em; }
    .subtitle { margin: 0; color: var(--app-muted); font-size: 14px; }
    .status { padding: 12px 14px; border-radius: 10px; font-size: 14px; }
    .status-error { background: #fef2f2; color: #991b1b; border: 1px solid #fecaca; }
  `]
})
export class LoginComponent implements OnInit {
  private readonly authService = inject(AuthService);
  private readonly route = inject(ActivatedRoute);

  state: LoginViewState = 'redirecting';
  errorMessage = '';

  ngOnInit(): void {
    const params = this.route.snapshot.queryParamMap;
    const oidcError = params.get('error') ?? params.get('error_description');

    if (oidcError) {
      this.state = 'error';
      this.errorMessage = 'Đăng nhập không thành công hoặc bạn không có quyền truy cập. Vui lòng thử đăng nhập lại.';
      return;
    }

    this.authService.login();
  }

  retry(): void {
    this.state = 'redirecting';
    this.errorMessage = '';
    this.authService.login();
  }
}
