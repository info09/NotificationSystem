import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { map, take } from 'rxjs';
import { AuthService } from './auth.service';

/**
 * Chặn truy cập nếu người dùng chưa xác thực hoặc không có vai trò SystemAdministrator.
 */
export const systemAdminGuard: CanActivateFn = () => {
  const authService = inject(AuthService);
  const router = inject(Router);

  return authService.isAuthenticated$.pipe(
    take(1),
    map((isAuthenticated) =>
      isAuthenticated && authService.isSystemAdministrator()
        ? true
        : router.createUrlTree(['/dashboard'])
    )
  );
};
