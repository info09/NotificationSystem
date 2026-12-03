# Keycloak (IdP) — dev setup (DEC-010, Phase 14 / ST-P14-02)

Keycloak là nhà cung cấp danh tính (`IdP`) của hệ thống (xem `docs/architecture.md` mục 8, `docs/decisions.md` DEC-010/DEC-011). Thư mục này chứa **realm được import tự động** khi chạy Keycloak ở môi trường dev qua Docker Compose.

> **Chỉ dành cho local/dev.** Realm JSON chứa giá trị **dev-only** (client secret mẫu, mật khẩu người dùng mẫu). **Không dùng cho staging/production** — các giá trị này phải được tạo/rotate trong Keycloak thật, qua TLS, không commit vào repo.

## 1. Thành phần realm (`import/notification-system-realm.json`)
- **Realm:** `notification-system`.
- **Realm roles** (ánh xạ vai trò nghiệp vụ → `RBAC`): `SystemAdministrator`, `BusinessOperator`, `IntegrationClient`.
- **Client `admin-ui`** — public, OIDC Authorization Code + **PKCE (S256)**, redirect/post-logout `http://localhost:4200/*`, web origin `http://localhost:4200`. Dùng cho đăng nhập `AdminUI` (FR-21).
- **Client `integration-client`** — confidential, **Service Account** (OAuth2 client credentials), secret dev mẫu. Service account được gán realm role `IntegrationClient` (FR-22).
- **Người dùng dev mẫu:** `sysadmin` (role `SystemAdministrator`, mật khẩu `admin123`), `operator` (role `BusinessOperator`, mật khẩu `operator123`). Chỉ để thử luồng đăng nhập ở dev.

## 2. Chạy (dev)
Keycloak được khai báo là service `keycloak` trong `docker/docker-compose.yml`, chạy `start-dev --import-realm` và tự import mọi file `*.json` trong `import/` (mount vào `/opt/keycloak/data/import`).

```bash
docker compose -f docker/docker-compose.yml up -d keycloak
```

- Admin Console: `http://localhost:8180` (tài khoản bootstrap: `KEYCLOAK_ADMIN`/`KEYCLOAK_ADMIN_PASSWORD`, mặc định `admin`/`admin`). Cổng host `8180` (nội bộ container `8080`); đổi ở `docker/docker-compose.yml` nếu trùng cổng trên máy.
- OIDC discovery của realm: `http://localhost:8180/realms/notification-system/.well-known/openid-configuration`.
- Issuer (nội bộ compose, để API validate ở ST-P14-03): `http://keycloak:8080/realms/notification-system`.

Import là **idempotent theo lần khởi tạo**: mặc định chỉ import khi realm chưa tồn tại. Để nạp lại sau khi sửa realm JSON ở dev, xóa volume/realm cũ rồi chạy lại (dev có thể reset):

```bash
docker compose -f docker/docker-compose.yml rm -sf keycloak
docker compose -f docker/docker-compose.yml up -d keycloak
```

## 3. Export realm (giữ reproducible)
Khi chỉnh realm qua Admin Console ở dev và muốn commit lại trạng thái, export về đúng file import:

```bash
# Chạy export một lần (server tạm) ra thư mục import đã mount
docker compose -f docker/docker-compose.yml exec keycloak \
  /opt/keycloak/bin/kc.sh export \
  --dir /opt/keycloak/data/import \
  --realm notification-system \
  --users realm_file
```

Sau khi export:
- File `import/notification-system-realm.json` sẽ được ghi đè bằng trạng thái hiện tại của realm.
- **Rà soát trước khi commit:** không để lọt secret/giá trị nhạy cảm thật; giữ các giá trị dev-only; không commit dữ liệu người dùng thật.
- Commit lại file để lần dựng sau tái lập đúng realm (reproducible).

## 4. Ghi chú chuyển sang staging/production
- Không dùng `start-dev` và không import realm chứa credential mẫu. Thay bằng `start` (build tối ưu), DB bền vững riêng cho Keycloak, TLS, và tạo client/secret/người dùng trong Keycloak thật (xem `docs/deploy.md`). Việc này thuộc các story sau, không nằm trong ST-P14-02 (chỉ dev).
