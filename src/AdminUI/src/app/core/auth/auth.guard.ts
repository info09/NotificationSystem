import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { map, take } from 'rxjs';
import { AuthService } from './auth.service';

/** Cho phép truy cập khi đã xác thực; ngược lại điều hướng tới màn đăng nhập (redirect OIDC). */
export const authGuard: CanActivateFn = () => {
  const authService = inject(AuthService);
  const router = inject(Router);

  return authService.isAuthenticated$.pipe(
    take(1),
    map((isAuthenticated) => (isAuthenticated ? true : router.createUrlTree(['/login'])))
  );
};
