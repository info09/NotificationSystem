# Notification System

Hệ thống gửi thông báo Modular Monolith (.NET 10 + Angular AdminUI). Hỗ trợ kênh `Email` và `InAppNotification`, xử lý bất đồng bộ qua RabbitMQ + Outbox/Inbox, retry/DLQ/resend, RBAC, và quản trị cấu hình qua AdminUI. Xác thực/ủy quyền dùng **Keycloak** làm nhà cung cấp danh tính (OIDC/OAuth2), API validate `JWT` RS256 qua JWKS (Phase 14, DEC-010).

## Thành phần chính

- **API** (`src/Hosts/Api`): HTTP API, validate `JWT` Keycloak (RS256/JWKS) + RBAC, health check, nghiệp vụ Notification/Admin/InApp.
- **Worker** (`src/Hosts/Worker`): publish Outbox, consume RabbitMQ, dispatch kênh, retry/DLQ, cập nhật trạng thái.
- **AdminUI** (`src/AdminUI`): Angular + Material, đăng nhập OIDC (Authorization Code + PKCE) tới Keycloak, quản trị vận hành và cấu hình.
- **Keycloak** (`IdP`): nhà cung cấp danh tính — quản lý người dùng/vai trò/mật khẩu, phát `JWT` cho AdminUI (OIDC), `IntegrationClient` (client credentials/Service Account) và `EndUser`. Realm `notification-system`.
- **PostgreSQL**: dữ liệu nghiệp vụ, Outbox/Inbox, InAppNotification, AuditLog, cấu hình, `EndUserProfile`.
- **RabbitMQ**: exchange/queue/DLQ cho luồng bất đồng bộ.
- **Mailpit** (dev): SMTP test cho kênh Email.

> **Lưu ý (Phase 14):** cơ chế xác thực nội bộ cũ (đăng nhập credential, phát `JWT` HS256, client credentials nội bộ, tự đặt lại mật khẩu) đã được thay bằng Keycloak và **code đã được gỡ ở ST-P14-08** (endpoint `/api/auth/*`, `/api/admin/users`; `UserAccount`/`IntegrationClientCredential`/`PasswordResetToken`; `JwtTokenIssuer` phát HS256; drop 3 bảng — DEC-019). API vẫn chạy **dual-mode** validate (DEC-012): có `Keycloak:Authority` → Keycloak (RS256/JWKS); không có → **chỉ còn nhánh VALIDATE HS256** cho giai đoạn chuyển tiếp/test — gỡ cùng đại tu test ở ST-P14-09.

## Chạy local bằng Docker Compose

```bash
docker compose -f docker/docker-compose.yml up -d --build
```

Mặc định:
- API: `http://localhost:8080`
- AdminUI: `http://localhost:4200`
- Keycloak: `http://localhost:8180` (realm `notification-system`; admin console dùng tài khoản admin trong `.env`)
- RabbitMQ Management: `http://localhost:15672` (`guest/guest`)
- Mailpit UI: `http://localhost:8025`
- PostgreSQL: `localhost:5432`

Biến môi trường: `.env` ở root repo (compose dùng `env_file: ../.env`). Không commit secret. Realm Keycloak được import tái lập từ `docker/keycloak/import/` (xem `docker/keycloak/README.md`).

> **Chạy API ngoài container (`dotnet run`, cổng 5000, Development):** `src/Hosts/Api/appsettings.Development.json` bật sẵn chế độ Keycloak trỏ authority `http://localhost:8180/realms/notification-system` (DEC-015) để nhận token Keycloak khi debug cục bộ.

## Luồng chính hiện tại

```mermaid
flowchart LR
    KC[(Keycloak IdP\nRealm notification-system)]
    ADMIN[AdminUI / Admin API] -->|OIDC Auth Code + PKCE| KC
    IC[IntegrationClient] -->|OAuth2 client credentials\nService Account| KC
    EU[EndUser] -->|OIDC login| KC
    KC -->|JWT RS256| ADMIN
    KC -->|JWT RS256| IC
    KC -->|JWT RS256| EU

    IC -->|POST /api/notifications + Bearer| API[API]
    IC -->|POST /api/integration-events + Bearer| API
    ADMIN -->|Bearer JWT| API
    EU -->|GET/PUT /api/in-app-notifications* + Bearer| API
    API -->|Validate RS256 via JWKS\nmap realm/client roles -> RBAC| KC

    API -->|Validate + Idempotency| NDB[(notification.Notifications\nPending)]
    API -->|Transactional Outbox| OUTBOX[(integration_messaging.OutboxMessages)]
    API -->|IntegrationEvent trace| IE[(integration_messaging.IntegrationEvents)]
    API -->|Sensitive actions| AUDIT[(administration.AuditLogRecords)]

    OUTBOX --> PUB[OutboxPublisherBackgroundService]
    PUB --> EX[Exchange notifications.topic]
    EX -->|notification.email.created| EQ[notifications.email.q]
    EX -->|notification.inapp.created| IQ[notifications.inapp.q]
    EQ -.DLQ.-> EDLQ[notifications.email.dlq]
    IQ -.DLQ.-> IDLQ[notifications.inapp.dlq]

    EQ --> W[NotificationWorker]
    IQ --> W
    W -->|Inbox MessageId + ConsumerName| INBOX[(InboxMessage)]
    W -->|IntegrationEventReceived\nresolve route + create Notification| NDB
    W -->|Pending -> Processing| NDB
    W --> DISP{Dispatch}

    DISP -->|Email| SMTP[SMTP / Mailpit]
    DISP -->|InApp| INAPP[(delivery.InAppNotifications\nUnread)]

    SMTP -->|Success/Fail| DLOG[(delivery.NotificationDeliveryLogs\n+ DeliveryAttempts)]
    INAPP -->|Success/Fail| DLOG
    DLOG --> NDB

    SMTP -->|Success| SENT[Processing -> Sent]
    INAPP -->|Success| SENT
    SENT --> NDB
    W -->|Ack| INBOX

    W -->|Retry 10s/30s/90s + jitter, max 3| W
    W -->|Non-retryable / max retry| DLQ[Nack requeue=false -> DLQ]

    API --> INAPP
    OPS[SystemAdministrator / BusinessOperator] -->|DLQ query/resend| API
    OPS -->|GET /api/admin/audit-logs| API
    OPS -->|GET /api/notifications/*/delivery-history| API
    API --> EDLQ
    API --> IDLQ
    API --> DLOG
```

## Chi tiết luồng

### 1. Xác thực & phân quyền (Keycloak — Phase 14)

- **Nguồn danh tính:** Keycloak (realm `notification-system`). Hệ thống **không** tự phát `JWT`, không lưu mật khẩu, không tự đặt lại mật khẩu — Keycloak đảm nhiệm.
- **API:** validate `JWT` do Keycloak phát — RS256, kiểm tra chữ ký qua **JWKS** của realm, đúng issuer + audience (`notification-system-api`); ánh xạ realm/client roles → RBAC hiện có (DEC-013). RBAC gồm `SystemAdministrator`, `BusinessOperator`, `IntegrationClient`.
- **AdminUI:** đăng nhập OIDC Authorization Code + PKCE (client `admin-ui`, public), đính kèm access token khi gọi `/api`, `Đăng xuất` = end-session Keycloak (thư viện `angular-auth-oidc-client`, DEC-014). Đã **gỡ** form đăng nhập credential + màn quên/đặt lại mật khẩu, và màn quản lý `UserAccount`/credential `IntegrationClient` (quản lý tại Keycloak Admin Console — DEC-016).
- **`IntegrationClient`:** lấy access token qua **OAuth2 client credentials** của Service Account Keycloak (client `integration-client`, confidential); API chỉ validate (không phát/không proxy token — DEC-017). Cách lấy token: `docs/deploy.md §2.1`.
- **`EndUser`:** xác thực qua Keycloak; định danh liên kết với subject (`sub`) Keycloak qua trường `EndUserProfile.KeycloakSubject` (DEC-018, xem mục 5).
- **IdentityAccess module:** sau ST-P14-08 chỉ còn validate token Keycloak + ánh xạ roles (`KeycloakRoleClaimsMapper`) + nhánh VALIDATE HS256 chuyển tiếp + caller context cho audit/correlation + RBAC, và quản lý `EndUserProfile` (dữ liệu nghiệp vụ). Đã **gỡ** endpoint `/api/auth/*`, `/api/admin/users` và toàn bộ `UserAccount`/`IntegrationClientCredential`/`PasswordResetToken`/`JwtTokenIssuer` (DEC-019).

### 2. Tạo & xử lý Thông báo

- `POST /api/notifications` (RBAC: `IntegrationClient`): validate, idempotency theo scope caller, tạo `Notification=Pending`, ghi Outbox cùng transaction.
- Outbox Publisher publish message lên `notifications.topic` với routing key theo kênh.
- Worker consume manual ack, kiểm tra `MessageId`, idempotency bằng `InboxMessage(MessageId, ConsumerName)`.
- Dispatch:
  - **Email**: render template/fallback HTML/plain-text, gửi qua `IEmailProvider` (SMTP/Mailpit).
  - **InApp**: tạo `InAppNotification` (`Unread`), idempotent theo `NotificationId + RecipientUserId`.
- Ghi `DeliveryAttempt`/`NotificationDeliveryLog` cho từng lần gửi/kết quả.
- Thành công: `Processing -> Sent`; lỗi tạm thời retry có backoff+jitter; lỗi không phục hồi/vượt ngưỡng -> DLQ.

### 3. IntegrationEvent end-to-end

- `POST /api/integration-events` (RBAC: `IntegrationClient`): validate envelope `messageId,eventId,eventType,occurredAt,source,idempotencyKey,version,payload`.
- Kiểm tra idempotency theo `MessageId`; trùng trả `200` + `Duplicate=true`.
- Resolve `IntegrationEventRoute` active theo `eventType`; validate mapping/payload tối thiểu (`recipient`, `channel` hoặc route channel, `content` hoặc template).
- Lưu `IntegrationEvent` + `OutboxMessage` (`IntegrationEventReceived`) trong cùng transaction DB của IntegrationMessaging.
- Outbox Publisher publish sang RabbitMQ; Worker consume, tạo `Notification` idempotent, dispatch kênh, ack/inbox.
- Trạng thái triển khai/kiểm thử: theo `docs/status.md`.

### 4. Retry / DLQ / Resend / AuditLog

- Retry tối đa 3 lần, delay 10s/30s/90s + jitter, cap 2 phút.
- Non-retryable hoặc hết retry: Nack `requeue=false` vào DLQ.
- Administration API/AdminUI hỗ trợ xem DLQ và `Resend` theo RBAC, có idempotency + AuditLog.
- `GET /api/admin/audit-logs` (RBAC: `AuditLogRead`): truy vấn AuditLog theo `action,targetType,actorUserId,fromUtc,toUtc,page,pageSize`.
- AuditLog ghi cho thao tác nhạy cảm: `Resend` DLQ và CRUD cấu hình `NotificationTemplate`/`NotificationChannelConfig`/`IntegrationEventRoute`.
- Trạng thái triển khai/kiểm thử: theo `docs/status.md`.

### 5. InApp pull/polling (EndUser qua Keycloak — ST-P14-07)

- `GET /api/in-app-notifications?unreadOnly=&page=&pageSize=`
- `GET /api/in-app-notifications/unread-count`
- `GET /api/in-app-notifications/{id}`
- `PUT /api/in-app-notifications/{id}/read` (idempotent)
- **Phân giải người nhận (DEC-018):** `EndUser` gọi API với `JWT` Keycloak (mang `sub`). API phân giải `sub` → `EndUserProfile.KeycloakSubject` → `ExternalUserId`, rồi lọc `InAppNotification` theo `ExternalUserId` (in-app được lưu theo định danh hệ thống nguồn khi dispatch, không đổi).
- **Kiểm soát truy cập:** yêu cầu đã xác thực (`RequireAuthorization()`) + ownership qua resolver. Thiếu `sub` → `401`; `sub` chưa liên kết hồ sơ → `403`; `EndUserProfile` ở trạng thái `Locked` → `403`.
- **Liên kết `sub` ↔ hồ sơ:** thiết lập qua đường quản trị `EndUserProfile` (`POST`/`PUT /api/admin/end-user-profiles`, trường `keycloakSubject`, kiểm tra trùng). *(Đăng nhập EndUser qua Keycloak thật + client EndUser trong realm thuộc ST-P14-09.)*

### 6. Cấu hình quản trị

- `NotificationTemplate`: CRUD `/api/admin/notification-templates`.
- `NotificationChannelConfig`: CRUD `/api/admin/notification-channel-configs`, không lộ secret.
- `IntegrationEventRoute`: CRUD `/api/admin/integration-event-routes`, mapping event -> template/kênh, validate thiếu mapping/trùng event type.
- `EndUserProfile`: CRUD `/api/admin/end-user-profiles` (khóa theo `ExternalUserId`; hỗ trợ `keycloakSubject` để liên kết với danh tính Keycloak của `EndUser`, khóa/mở khóa hồ sơ).
- RBAC: `SystemAdministrator`.
- AdminUI có màn hình quản lý tương ứng (danh sách/form CRUD, loading/empty/error/success, filter Áp dụng/Xóa bộ lọc).

> **Người dùng đăng nhập (`SystemAdministrator`/`BusinessOperator`) và client `IntegrationClient`** được quản lý tại **Keycloak Admin Console** (tạo user + gán realm role; tạo client confidential + Service Account + gán role `IntegrationClient`), không còn trong AdminUI (DEC-016). Tạo client tích hợp mới: nhái client mẫu trong `docker/keycloak/import/notification-system-realm.json` hoặc tạo trong Admin Console (bật Service account + audience mapper `notification-system-api` + gán role `IntegrationClient`).

### 7. Truy vết, lịch sử gửi & Observability

- `NotificationDeliveryLog`/`DeliveryAttempt`: ghi nhận kết quả gửi, attempt, lỗi, thời gian; truy vấn theo Notification.
- `GET /api/notifications/{id}/delivery-history` (theo RBAC): tra cứu lịch sử gửi/thử gửi.
- Health check: `GET /health`, `GET /health/ready` (DB, RabbitMQ).
- Observability: Serilog structured log + correlation/trace id, OpenTelemetry (HTTP/EF Core/worker ở mức MVP).

## Trạng thái chính

- **NotificationStatus**: `Pending -> Processing -> Sent/Failed` (có luồng resend theo nghiệp vụ).
- **ReadStatus (InAppNotification)**: `Unread -> Read`.

## Trạng thái dự án hiện tại

- Phase 0–13: các story đã được tick Done trong `docs/status.md`.
- **Phase 14 (tích hợp IdP Keycloak, DEC-010):** ST-P14-01→07 **đã xong** — thiết kế/tài liệu, dựng Keycloak dev trong compose, API validate RS256/JWKS (dual-mode), ánh xạ Keycloak roles → RBAC, AdminUI đăng nhập OIDC + PKCE, `IntegrationClient` qua client credentials/Service Account, `EndUser` xác thực qua Keycloak + liên kết `EndUserProfile.KeycloakSubject`. **Còn lại:** ST-P14-08 (gỡ cơ chế auth nội bộ bị thay thế + di trú), ST-P14-09 (kiểm thử Testcontainers Keycloak thật cho validate token/RBAC/OIDC/client credentials/EndUser).
- Phase 12: Đại ca xác nhận đóng (2026-11-27). Một số hạng mục còn thiếu bằng chứng test/load/staging thực tế; xem `docs/reports/mvp-fr-nfr-verification.md` và Blocker/Risk log trong `docs/status.md`.
- **Deploy production:** chỉ thực hiện khi có xác nhận rõ ràng từ Đại ca trong cùng phiên làm việc.

## Cấu trúc thư mục

```text
src/
  Hosts/
    Api/                    # HTTP API host
    Worker/                 # Background worker host
  Modules/
    Administration/         # Dashboard, DLQ/Audit/Admin operations
    Delivery/               # Email/InApp dispatch, InApp storage/query
    IdentityAccess/         # Validate JWT Keycloak (RS256/JWKS) + RBAC mapping, EndUserProfile
    IntegrationMessaging/   # IntegrationEvent, Outbox/Inbox/RabbitMQ topology
    Notification/           # Notification domain/application
    TemplateConfiguration/  # NotificationTemplate, NotificationChannelConfig, IntegrationEventRoute
  BuildingBlocks/           # SharedKernel, Observability
  AdminUI/                  # Angular AdminUI
docs/                       # PRD, architecture, status, deploy...
docker/                     # docker-compose, Dockerfiles
tests/                      # Unit/Integration/E2E
```

## Kiểm thử

```bash
# .NET
dotnet test tests/UnitTests/UnitTests.csproj
dotnet test tests/IntegrationTests/IntegrationTests.csproj
dotnet test tests/E2ETests/E2ETests.csproj

# AdminUI
cd src/AdminUI
npm install
npm run build
npm test -- --watch=false --browsers=ChromeHeadless
```

## Tài liệu liên quan

- `docs/prd.md` - yêu cầu nghiệp vụ (FR-21→FR-25: tích hợp Keycloak)
- `docs/architecture.md` - kiến trúc và quyết định kỹ thuật (mục 8: tích hợp Keycloak)
- `docs/decisions.md` - nhật ký quyết định (DEC-010→DEC-018: Keycloak/IdP)
- `docs/status.md` - tiến độ story/phase (nguồn sự thật tiến độ)
- `docs/deploy.md` - hướng dẫn deploy/vận hành (§2.1: IntegrationClient lấy token Keycloak)
- `docs/domain-glossary.md` - thuật ngữ chuẩn
- `docs/ux.md` - đặc tả UI
- `docs/conventions.md` - quy ước code/test
- `docker/keycloak/README.md` - import/export realm Keycloak
