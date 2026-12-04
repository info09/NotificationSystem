import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { OidcSecurityService } from 'angular-auth-oidc-client';
import { Observable, catchError, switchMap, throwError } from 'rxjs';

/**
 * Xử lý 401 từ API nội bộ (DEC-014): thử làm mới access token (refresh token online) đúng MỘT lần
 * rồi gọi lại request với token mới. Nếu làm mới thất bại (phiên thực sự hết hiệu lực) thì để lỗi
 * truyền ra cho component xử lý.
 *
 * KHÔNG tự redirect đăng nhập (authorize) tại đây: khi token hợp lệ nhưng API vẫn trả 401
 * (ví dụ cấu hình validate sai), re-authorize sẽ chỉ lấy token mới rồi bị từ chối tiếp → vòng lặp
 * redirect vô hạn. Trường hợp chưa đăng nhập đã được các route guard xử lý khi điều hướng.
 * Việc gắn access token vào request do interceptor của thư viện OIDC đảm nhiệm (secureRoutes).
 */
export const apiErrorInterceptor: HttpInterceptorFn = (req, next) => {
  const oidc = inject(OidcSecurityService);

  return next(req).pipe(
    catchError((error: unknown) => {
      const isApiUnauthorized =
        error instanceof HttpErrorResponse &&
        error.status === 401 &&
        req.url.includes('/api/');

      if (!isApiUnauthorized) {
        return throwError(() => error);
      }

      // Thử làm mới phiên đúng một lần; chỉ gọi lại request khi có token mới.
      return oidc.forceRefreshSession().pipe(
        switchMap((result) => {
          if (!result?.isAuthenticated || !result.accessToken) {
            return throwError(() => error) as Observable<never>;
          }

          const retried = req.clone({
            setHeaders: { Authorization: `Bearer ${result.accessToken}` }
          });
          return next(retried);
        }),
        // Làm mới lỗi (refresh token hết hạn/không hợp lệ) → trả lỗi 401 gốc, không lặp redirect.
        catchError(() => throwError(() => error))
      );
    })
  );
};
