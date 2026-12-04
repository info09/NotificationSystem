/**
 * Cấu hình môi trường AdminUI (mặc định: dev).
 *
 * OIDC: đăng nhập qua Keycloak (Authorization Code + PKCE) — DEC-010/DEC-014, FR-21.
 * Giá trị dev khớp realm/client dựng ở ST-P14-02 (realm `notification-system`,
 * client public `admin-ui`, Keycloak host 8180). Môi trường non-local ghi đè bằng
 * `environment.<config>.ts` + fileReplacements trong `angular.json` (không commit secret thật).
 */
export const environment = {
  production: false,
  oidc: {
    authority: 'http://localhost:8180/realms/notification-system',
    clientId: 'admin-ui',
    // Redirect về gốc app (khớp redirect URI `http://localhost:4200/*` của client Keycloak).
    redirectUrl: `${window.location.origin}`,
    postLogoutRedirectUri: `${window.location.origin}`,
    // Không dùng `offline_access`: client/realm không cho phép offline token cho SPA trình duyệt
    // (Keycloak trả 400 not_allowed). Với useRefreshToken=true, Keycloak vẫn cấp refresh token
    // (online) cho luồng Authorization Code để silent renew.
    scope: 'openid profile email',
    // Các route gắn access token tự động (API nội bộ, gọi qua proxy `/api`).
    secureRoutes: ['/api']
  }
};
