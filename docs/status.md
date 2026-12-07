# Status — Kế hoạch & Tiến độ dự án (Notification System)

> **Nguồn sự thật duy nhất về tiến độ dự án.** File này tổng hợp từ `docs/prd.md`, `docs/domain-glossary.md`, `docs/architecture.md`, `docs/ux.md`, `docs/deploy.md`, `docs/conventions.md`, `docs/decisions.md`. Tên phase/hạng mục/story và thuật ngữ nghiệp vụ/UI phải dùng đúng `docs/domain-glossary.md`.

## 1. Tổng quan phase

| Phase | Tên phase | Mục tiêu | Phụ thuộc chính |
|---|---|---|---|
| 0 | Hạ tầng, CI/CD & khung mã nguồn | Dựng nền tảng triển khai (Docker Compose, GitHub Actions, cấu trúc Clean Architecture theo module, scaffold `AdminUI`) trước mọi phase triển khai tính năng/deploy thật | `docs/deploy.md`, `docs/conventions.md`, `docs/architecture.md` |
| 1 | `IdentityAccess`: `JwtBearer`, `RBAC` & `AdminUI` `Đăng nhập`/`Đăng xuất` | Thiết lập xác thực/phân quyền nền tảng trước các tính năng cần bảo vệ | Phase 0 |
| 2 | Nền tảng `Cơ sở dữ liệu`, `HealthCheck` & `Observability` | Thiết lập lưu trữ, migration, health/readiness, logging/tracing nền tảng | Phase 0, 1 |
| 3 | Module `Notification`: `CreateNotificationRequest`, `IdempotencyKey` & tra cứu `Thông báo` | Tạo/tiếp nhận và quản lý vòng đời `Notification` ở mức API + truy vấn vận hành cơ bản | Phase 1, 2 |
| 4 | `IntegrationMessaging`: `TransactionalOutbox`, `OutboxMessage` & `RabbitMQ` publish | Đảm bảo publish `Message` nhất quán DB–broker | Phase 2, 3 |
| 5 | `NotificationWorker`, `InboxPattern`/`InboxMessage` & consume | Xử lý nền idempotent, chuyển `NotificationStatus`, concurrency | Phase 4 |
| 6 | `Retry`, `ExponentialBackoff`, `DeadLetterQueue` & `Resend` | Chịu lỗi tạm thời, DLQ và luồng gửi lại an toàn | Phase 5 |
| 7 | Kênh `Email` & `Thông báo trong ứng dụng` (`InAppNotification`) | Dispatch đa kênh MVP, in-app pull/polling và `ReadStatus` | Phase 5, 6 |
| 8 | `NotificationDeliveryLog`, `DeliveryAttempt` & truy vết | Ghi nhận lịch sử/lần thử gửi và phục vụ tra cứu điều tra | Phase 5, 6, 7 |
| 9 | `AdminUI` `Tổng quan` (`Dashboard`) & hoàn thiện vận hành | Hiển thị tổng quan/health/tình trạng và hoàn thiện trải nghiệm tra cứu/vận hành theo `docs/ux.md` | Phase 1, 2, 3, 6, 8 |
| 10 | Cấu hình quản trị: `Mẫu thông báo`, `Cấu hình kênh thông báo`, `Định tuyến sự kiện tích hợp` | Cung cấp cấu hình quản trị CRUD và UI tương ứng | Phase 1, 2, 3 |
| 11 | `IntegrationEvent` end-to-end & `AuditLog` | Tiếp nhận `IntegrationEvent`, định tuyến cấu hình, ghi `AuditLog` thao tác nhạy cảm | Phase 3, 4, 5, 10 |
| 12 | Hardening, kiểm thử hiệu năng/tải & quy trình deploy staging/production | Đạt mục tiêu NFR/metric MVP, xác minh pipeline và quy trình deploy/rollback | Phase 0–11 |
| 13 | Quản lý user & credential (`IdentityAccess`, `EndUser`) | Quản lý tài khoản/vai trò/credential trong app, phát `JwtBearer` (login & client credentials), tự đặt lại mật khẩu, quản lý hồ sơ `EndUser` nhận in-app | Phase 1, 2 (hạ tầng gửi email cho reset mật khẩu; liên quan Phase 7) |
| 14 | Tích hợp `IdP` Keycloak (thay xác thực nội bộ) | Tích hợp Keycloak làm nhà cung cấp danh tính chính: xác thực OIDC/OAuth2, API validate `JwtBearer` do Keycloak phát (RS256/JWKS, issuer/audience của realm), `RBAC` ánh xạ từ Keycloak roles; thay auth nội bộ (đăng nhập credential, client credentials nội bộ, `JWT` HS256, tự đặt lại mật khẩu). `EndUser` cũng xác thực qua Keycloak. (Kế hoạch — DEC-010, FR-21→FR-25.) | Phase 1, 2, 13 |

## 2. Chi tiết phase & stories

> **Quy ước mã story:** `ST-P{phase}-{số}` (ví dụ `ST-P0-01`). Mỗi story là đơn vị việc đủ nhỏ để hoàn thành trong 1 prompt.
>
> **Quy ước tick:** Chỉ tick `- [x]` khi story đã có **unit test + integration test + e2e test liên quan đều pass** theo `docs/conventions.md` (theo phạm vi liên quan của story). Không tick nếu mới chỉ "chạy được" hoặc thiếu tầng test liên quan.

### Phase 0 — Hạ tầng, CI/CD & khung mã nguồn
- **Mục tiêu:** Thiết lập khung dự án Modular Monolith (mỗi module backend là Clean Architecture), môi trường local Docker Compose, template cấu hình/secret an toàn, và CI/CD GitHub Actions có gate test trước deploy (theo `docs/deploy.md`).
- **FR/NFR liên quan:** NFR-08, NFR-10 (nền tảng); hỗ trợ toàn bộ FR/NFR về khả năng triển khai/kiểm thử.
- **Stories:**
  - [x] **ST-P0-01** — Khởi tạo cấu trúc thư mục/solution `src`, `tests`, `docker`, `docs`, `.github/workflows` theo `docs/conventions.md` (skeleton build được).
  - [x] **ST-P0-02** — Khởi tạo module backend theo Clean Architecture (`Domain/Application/Infrastructure/Presentation`) cho `Notification`, `TemplateConfiguration`, `IntegrationMessaging`, `Delivery`, `Administration`, `IdentityAccess` và `BuildingBlocks`.
  - [x] **ST-P0-03** — Khởi tạo Hosts `Api`, `Worker` và scaffold `AdminUI` (Angular SPA) theo cấu trúc chuẩn; cấu hình tham chiếu/DI cơ bản.
  - [x] **ST-P0-04** — Thiết lập `docker-compose` local/dev cho `postgres`, `rabbitmq`, `mailpit`, `api`, `worker`, `admin-ui` (skeleton chạy được, network/volumes cơ bản).
  - [x] **ST-P0-05** — Tạo `.env.example` và cơ chế nạp cấu hình local cho các biến bắt buộc theo `docs/deploy.md` (không commit secret).
  - [x] **ST-P0-06** — Thiết lập khung `tests/UnitTests`, `tests/IntegrationTests`, `tests/E2ETests` (bao gồm cấu hình Testcontainers/Docker cho integration khi áp dụng) và lệnh chạy test chuẩn.
  - [x] **ST-P0-07** — Thiết lập GitHub Actions CI: build + lint/format cơ bản + gate `unit → integration → e2e`, fail thì dừng pipeline.
  - [x] **ST-P0-08** — Xác minh pipeline và môi trường local chạy pass (build, compose smoke, test scaffold các tầng liên quan) theo quy ước tick.

### Phase 1 — `IdentityAccess`: `JwtBearer`, `RBAC` & `AdminUI` `Đăng nhập`/`Đăng xuất`
- **Mục tiêu:** Bảo vệ API/AdminUI bằng `JwtBearer` + `RBAC` (`SystemAdministrator`, `BusinessOperator`, `IntegrationClient`) và cung cấp luồng `Đăng nhập`/`Đăng xuất` trên `AdminUI`.
- **FR/NFR liên quan:** FR-01, FR-06, FR-09, FR-16, NFR-05.
- **UI (theo `docs/ux.md`):** Màn hình `Đăng nhập` / `Login`, hành động `Đăng xuất` / `Logout`, guard/điều hướng theo vai trò.
- **Stories:**
  - [x] **ST-P1-01** — Triển khai xác thực `JwtBearer` trong module `IdentityAccess` (cấu hình issuer/audience/signing key, validate token).
  - [x] **ST-P1-02** — Triển khai `RBAC` cho vai trò `SystemAdministrator`, `BusinessOperator`, `IntegrationClient` và policy/authorization handlers.
  - [x] **ST-P1-03** — Áp dụng bảo vệ endpoint API theo `RBAC` (bao gồm endpoint quản trị nhạy cảm) và chuẩn hóa lỗi 401/403 (ProblemDetails).
  - [x] **ST-P1-04** — Dựng `AdminUI` màn hình `Đăng nhập` / `Login` (form, validation, loading/empty/error/success) và tích hợp luồng xác thực.
  - [x] **ST-P1-05** — Triển khai `Đăng xuất` / `Logout`, quản lý phiên/token phía client an toàn, route guard và điều hướng tới `Tổng quan` / `Dashboard` sau đăng nhập.
  - [x] **ST-P1-06** — Hoàn thiện kiểm thử unit/integration/e2e liên quan luồng xác thực/phân quyền và UI `Đăng nhập`/`Đăng xuất`.

### Phase 2 — Nền tảng `Cơ sở dữ liệu`, `HealthCheck` & `Observability`
- **Mục tiêu:** Thiết lập PostgreSQL/EF Core, migration, `HealthCheck` và `StructuredLog`/`CorrelationId`/OpenTelemetry cơ bản.
- **FR/NFR liên quan:** FR-15, NFR-02, NFR-06, NFR-07, NFR-08.
- **Stories:**
  - [x] **ST-P2-01** — Thiết lập kết nối PostgreSQL, DbContext/EF Core và cấu trúc persistence theo module (Clean Architecture).
  - [x] **ST-P2-02** — Thiết lập chiến lược migration EF Core, transaction cơ bản và quy trình áp dụng trong môi trường local/dev.
  - [x] **ST-P2-03** — Triển khai `HealthCheck` `GET /health` (liveness) và `GET /health/ready` (readiness: API, Database, RabbitMQ).
  - [x] **ST-P2-04** — Triển khai `StructuredLog` (Serilog) với enrichment `CorrelationId` (`messageId`, `notificationId`, trace id) và middleware liên quan.
  - [x] **ST-P2-05** — Tích hợp OpenTelemetry cơ bản cho HTTP, EF Core, worker/RabbitMQ (mức khả thi MVP) và cấu hình theo môi trường.
  - [x] **ST-P2-06** — Hoàn thiện kiểm thử unit/integration/e2e liên quan DB, health, logging/tracing.

### Phase 3 — Module `Notification`: `CreateNotificationRequest`, `IdempotencyKey` & tra cứu `Thông báo`
- **Mục tiêu:** Cho phép `IntegrationClient` tạo `Notification` qua API an toàn/idempotent và cho `Quản trị viên hệ thống`/`Nhân viên vận hành` tra cứu `Thông báo` trong `AdminUI`.
- **FR/NFR liên quan:** FR-01, FR-06, FR-10 (phạm vi tạo yêu cầu), NFR-01, NFR-02, NFR-05, NFR-07.
- **UI (theo `docs/ux.md`):** `Thông báo` / `Notification` — danh sách và chi tiết cơ bản, bộ lọc `Trạng thái thông báo`/`Kênh thông báo`/thời gian.
- **Stories:**
  - [x] **ST-P3-01** — Triển khai domain `Notification` (`NotificationStatus`: `Pending`/`Processing`/`Sent`/`Failed`, `Recipient`, kênh/nội dung hoặc template ref) và quy tắc nghiệp vụ cơ bản.
  - [x] **ST-P3-02** — Triển khai application/use case và persistence cho tạo/truy vấn `Notification` theo Clean Architecture.
  - [x] **ST-P3-03** — Triển khai API tạo `Notification` từ `CreateNotificationRequest` (JWT + RBAC, validation, trả `notificationId`) với xử lý `IdempotencyKey` chống tạo trùng.
  - [x] **ST-P3-04** — Triển khai API truy vấn danh sách/chi tiết `Notification` (lọc trạng thái/kênh/thời gian, phân trang) theo quyền.
  - [x] **ST-P3-05** — Dựng `AdminUI` danh sách `Thông báo` (bảng, bộ lọc, phân trang, loading/empty/error/success).
  - [x] **ST-P3-06** — Dựng `AdminUI` chi tiết `Thông báo` cơ bản (thông tin, `Trạng thái thông báo`, `Mã tương quan`, loading/empty/error/success).
  - [x] **ST-P3-07** — Hoàn thiện kiểm thử unit/integration/e2e liên quan tạo, idempotency, truy vấn và UI `Thông báo`.

### Phase 4 — `IntegrationMessaging`: `TransactionalOutbox`, `OutboxMessage` & `RabbitMQ` publish
- **Mục tiêu:** Bảo đảm tính nhất quán khi phát hành `Message` qua `RabbitMQ` bằng `TransactionalOutbox`/`OutboxMessage`.
- **FR/NFR liên quan:** FR-03, FR-04, NFR-02, NFR-04, NFR-07.
- **Stories:**
  - [x] **ST-P4-01** — Thiết kế/triển khai entity & persistence `OutboxMessage` và tích hợp ghi outbox trong cùng transaction DB với nghiệp vụ.
  - [x] **ST-P4-02** — Cấu hình `RabbitMQ` topology MVP (`notifications.topic`, `notifications.email.q`, `notifications.inapp.q`, DLQ tương ứng, routing keys).
  - [x] **ST-P4-03** — Triển khai Outbox Publisher (BackgroundService) đọc `OutboxMessage` chưa publish, publish `Message` và cập nhật trạng thái an toàn.
  - [x] **ST-P4-04** — Bổ sung cơ chế retry/xử lý lỗi publish outbox theo chính sách an toàn (không mất bản ghi đã commit).
  - [x] **ST-P4-05** — Hoàn thiện kiểm thử unit/integration/e2e liên quan `TransactionalOutbox`, publish và topology `RabbitMQ`.

### Phase 5 — `NotificationWorker`, `InboxPattern`/`InboxMessage` & consume
- **Mục tiêu:** Xử lý `Message` nền với at-least-once + idempotent (`InboxPattern`/`InboxMessage`, `MessageId`), chuyển trạng thái và kiểm soát concurrency.
- **FR/NFR liên quan:** FR-05, FR-06, FR-07, FR-10, NFR-02, NFR-03, NFR-07.
- **Stories:**
  - [x] **ST-P5-01** — Triển khai entity & persistence `InboxMessage`/`InboxPattern` với ràng buộc unique theo `MessageId` và ngữ cảnh xử lý cần thiết.
  - [x] **ST-P5-02** — Triển khai `NotificationWorker` consume `Queue`, kiểm tra inbox/idempotency và `ack` sau xử lý an toàn.
  - [x] **ST-P5-03** — Triển khai luồng cập nhật `NotificationStatus` (`Pending`→`Processing`→`Sent`/`Failed`) trong xử lý nền.
  - [x] **ST-P5-04** — Triển khai giới hạn concurrency (mặc định 5/worker, cấu hình được) và hỗ trợ chạy nhiều worker instance (competing consumers).
  - [x] **ST-P5-05** — Hoàn thiện kiểm thử unit/integration/e2e liên quan consume, idempotency và concurrency.

### Phase 6 — `Retry`, `ExponentialBackoff`, `DeadLetterQueue` & `Resend`
- **Mục tiêu:** Tự động `Retry` lỗi tạm thời, cô lập lỗi vào `DeadLetterQueue` và hỗ trợ `Resend` idempotent từ `AdminUI`.
- **FR/NFR liên quan:** FR-08, FR-09, NFR-02, NFR-04, NFR-05.
- **UI (theo `docs/ux.md`):** `Hàng đợi thư chết` / `DeadLetterQueue` (danh sách, chi tiết) và thao tác `Gửi lại` / `Resend`.
- **Stories:**
  - [x] **ST-P6-01** — Triển khai phân loại lỗi retryable/non-retryable và chính sách `Retry` tối đa 3 lần với `ExponentialBackoff` + jitter.
  - [x] **ST-P6-02** — Triển khai chuyển `Message` vào `DeadLetterQueue` khi vượt ngưỡng/không xử lý được theo chính sách.
  - [x] **ST-P6-03** — Triển khai API truy vấn `DeadLetterQueue` và luồng `Resend` idempotent theo `RBAC` (kèm `AuditLog` thao tác nhạy cảm).
  - [x] **ST-P6-04** — Dựng `AdminUI` danh sách `Hàng đợi thư chết` (lọc/chi tiết tóm tắt, loading/empty/error/success).
  - [x] **ST-P6-05** — Dựng `AdminUI` chi tiết DLQ và thao tác `Gửi lại` (modal xác nhận, trạng thái xử lý, kết quả success/error).
  - [x] **ST-P6-06** — Hoàn thiện kiểm thử unit/integration/e2e liên quan retry, DLQ và `Resend`.

### Phase 7 — Kênh `Email` & `Thông báo trong ứng dụng` (`InAppNotification`)
- **Mục tiêu:** Gửi `Notification` qua `Email` và `InAppNotification` theo abstraction kênh, hỗ trợ pull/polling và `ReadStatus`.
- **FR/NFR liên quan:** FR-11, FR-12, FR-13, NFR-01, NFR-02.
- **Stories:**
  - [x] **ST-P7-01** — Triển khai domain `Email`/abstraction `EmailProvider` và cấu hình `SmtpClient` + Mailpit cho môi trường dev.
  - [x] **ST-P7-02** — Triển khai gửi `Email` qua SMTP (`EmailProvider`, Mailpit dev), hỗ trợ HTML/plain-text fallback và render nội dung/template.
  - [x] **ST-P7-03** — Triển khai lưu `InAppNotification` và API pull/polling (danh sách, chi tiết, số chưa đọc) cho `EndUser`.
  - [x] **ST-P7-04** — Triển khai cập nhật `ReadStatus` (`Unread`/`Read`) và API đánh dấu đã đọc.
  - [x] **ST-P7-05** — Tích hợp cập nhật kết quả dispatch kênh vào luồng worker/trạng thái xử lý.
  - [x] **ST-P7-06** — Hoàn thiện kiểm thử unit/integration/e2e liên quan dispatch kênh, `Email`, `InAppNotification` và `ReadStatus`.

### Phase 8 — `NotificationDeliveryLog`, `DeliveryAttempt` & truy vết
- **Mục tiêu:** Ghi nhận và truy vấn lịch sử gửi/thử gửi phục vụ điều tra vận hành.
- **FR/NFR liên quan:** FR-14, FR-08, NFR-06, NFR-08.
- **UI (theo `docs/ux.md`):** `Nhật ký gửi thông báo` / `NotificationDeliveryLog` và `Lần thử gửi` / `DeliveryAttempt` trong chi tiết `Thông báo`.
- **Stories:**
  - [x] **ST-P8-01** — Triển khai entity & persistence `NotificationDeliveryLog` và `DeliveryAttempt` (thời gian, kênh, kết quả, lỗi, retry, `Mã tương quan`).
  - [x] **ST-P8-02** — Ghi nhận `DeliveryAttempt`/`NotificationDeliveryLog` trong luồng gửi, `Retry` và kết quả xử lý kênh.
  - [x] **ST-P8-03** — Triển khai API truy vấn lịch sử/truy vết theo `Notification` (lọc/phân trang theo quyền, retention cấu hình).
  - [x] **ST-P8-04** — Dựng UI hiển thị `Nhật ký gửi thông báo` & `Lần thử gửi` trong chi tiết `Thông báo` (loading/empty/error/success).
  - [x] **ST-P8-05** — Hoàn thiện kiểm thử unit/integration/e2e liên quan ghi nhận và truy vết lịch sử gửi.

### Phase 9 — `AdminUI` `Tổng quan` (`Dashboard`) & hoàn thiện vận hành
- **Mục tiêu:** Cung cấp màn hình `Tổng quan` và hoàn thiện trải nghiệm tra cứu/vận hành nhất quán theo `docs/ux.md`.
- **FR/NFR liên quan:** FR-15, FR-16, NFR-05, NFR-06.
- **UI (theo `docs/ux.md`):** `Tổng quan` / `Dashboard`, pattern UI vận hành nhất quán.
- **Stories:**
  - [x] **ST-P9-01** — Triển khai API/tổng hợp dữ liệu `Tổng quan` (tóm tắt `Trạng thái thông báo`, DLQ cần chú ý, trạng thái `Kiểm tra sức khỏe`).
  - [x] **ST-P9-02** — Dựng `AdminUI` màn hình `Tổng quan` / `Dashboard` (thẻ tổng hợp, lối tắt, loading/empty/error/success).
  - [x] **ST-P9-03** — Chuẩn hóa component/pattern UI (table, filter, modal, toast, empty state, skeleton, badge trạng thái) theo `docs/ux.md`.
  - [x] **ST-P9-04** — Chuẩn hóa thuật ngữ hiển thị theo `docs/domain-glossary.md` và responsive tối thiểu trên các màn hình `AdminUI` MVP.
  - [x] **ST-P9-05** — Hoàn thiện kiểm thử unit/integration/e2e liên quan `Tổng quan` và trải nghiệm vận hành.

### Phase 10 — Cấu hình quản trị: `Mẫu thông báo`, `Cấu hình kênh thông báo`, `Định tuyến sự kiện tích hợp`
- **Mục tiêu:** Quản trị viên cấu hình template/kênh/định tuyến sự kiện qua API và `AdminUI`.
- **FR/NFR liên quan:** FR-16, FR-11, FR-12, FR-02, NFR-05.
- **UI (theo `docs/ux.md`):** `Mẫu thông báo` / `NotificationTemplate`, `Cấu hình kênh thông báo` / `NotificationChannelConfig`, `Định tuyến sự kiện tích hợp` / `IntegrationEventRoute`.
- **Stories:**
  - [x] **ST-P10-01** — Triển khai CRUD API & persistence cho `Mẫu thông báo` / `NotificationTemplate` theo `RBAC`.
  - [x] **ST-P10-02** — Triển khai CRUD/quản lý `Cấu hình kênh thông báo` / `NotificationChannelConfig` (không lộ secret) theo `RBAC`.
  - [x] **ST-P10-03** — Triển khai CRUD/quản lý `Định tuyến sự kiện tích hợp` / `IntegrationEventRoute` (mapping event → template/kênh) theo `RBAC`.
  - [x] **ST-P10-04** — Dựng `AdminUI` màn hình quản lý `Mẫu thông báo` (danh sách/form CRUD, loading/empty/error/success).
  - [x] **ST-P10-05** — Dựng `AdminUI` màn hình quản lý `Cấu hình kênh thông báo` (loading/empty/error/success).
  - [x] **ST-P10-06** — Dựng `AdminUI` màn hình quản lý `Định tuyến sự kiện tích hợp` (loading/empty/error/success).
  - [x] **ST-P10-07** — Hoàn thiện kiểm thử unit/integration/e2e liên quan cấu hình quản trị và UI tương ứng.

### Phase 11 — `IntegrationEvent` end-to-end & `AuditLog`
- **Mục tiêu:** Tiếp nhận `IntegrationEvent`, ánh xạ qua `IntegrationEventRoute` tạo `Notification`, và ghi `AuditLog` cho thao tác nhạy cảm.
- **FR/NFR liên quan:** FR-02, FR-03, FR-10, FR-16, NFR-05, NFR-07.
- **Stories:**
  - [x] **ST-P11-01** — Triển khai tiếp nhận/validate `IntegrationEvent` theo envelope chuẩn (`messageId`, `eventId`, `eventType`, `occurredAt`, `source`, `idempotencyKey`, `version`, `payload`) và ghi nhận truy vết.
  - [x] **ST-P11-02** — Triển khai luồng map `IntegrationEvent` → `Notification` theo `IntegrationEventRoute` (event mẫu MVP).
  - [x] **ST-P11-03** — Kết nối luồng `IntegrationEvent` end-to-end qua `TransactionalOutbox`/`RabbitMQ`/`NotificationWorker` với `Idempotency` đảm bảo.
  - [x] **ST-P11-04** — Triển khai `AuditLog` cho thao tác quản trị/vận hành nhạy cảm (cấu hình, `Gửi lại`) và API truy vấn theo quyền.
  - [x] **ST-P11-05** — Hoàn thiện kiểm thử unit/integration/e2e liên quan `IntegrationEvent` end-to-end và `AuditLog`.

### Phase 12 — Hardening, kiểm thử hiệu năng/tải & quy trình deploy staging/production
- **Mục tiêu:** Xác minh độ tin cậy/hiệu năng/khả năng vận hành đạt mục tiêu MVP và sẵn sàng deploy theo `docs/deploy.md`.
- **FR/NFR liên quan:** NFR-01, NFR-02, NFR-03, NFR-04, NFR-06, NFR-08, NFR-09, NFR-10; xác nhận FR-01→FR-16.
- **Stories:**
  - [x] **ST-P12-01** — Hoàn thiện và chuẩn hóa bộ integration tests luồng chính (outbox/inbox/retry/DLQ/idempotency, `Email`/`InAppNotification`) theo `docs/conventions.md`. (Đóng theo xác nhận Đại ca 2026-11-27; chưa có bằng chứng test pass đầy đủ trong phiên.)
  - [x] **ST-P12-02** — Đo và cải thiện coverage unit test core modules theo mục tiêu (~70% core, định hướng) và xử lý khoảng trống quan trọng. (Đóng theo xác nhận Đại ca 2026-11-27; chưa có số đo coverage thực tế.)
  - [x] **ST-P12-03** — Thực hiện load/performance test (k6/NBomber) cho tiếp nhận và xử lý; tinh chỉnh để đánh giá/đạt mục tiêu NFR-01, NFR-03. (Đóng theo xác nhận Đại ca 2026-11-27; chưa có số đo load/tuning thực tế.)
  - [x] **ST-P12-04** — Rà soát và hardening bảo mật tối thiểu (JWT/RBAC, rate limit, CORS, che giấu PII/secret, audit, validation) cùng kiểm thử liên quan. (Đóng theo xác nhận Đại ca 2026-11-27; chưa có bằng chứng test pass đầy đủ trong phiên.)
  - [x] **ST-P12-05** — Chuẩn hóa tài liệu/artefact vận hành deploy (compose staging/production, env, backup/migration/rollback runbook) theo `docs/deploy.md`. (Đóng theo xác nhận Đại ca 2026-11-27; chưa có xác minh artefact vận hành thực tế.)
  - [x] **ST-P12-06** — Xác minh deploy staging theo checklist (pre-check → build → migrate → deploy → smoke test/e2e) và ghi nhận kết quả. (Đóng theo xác nhận Đại ca 2026-11-27; chưa có bằng chứng staging deploy/smoke thực tế.)
  - [x] **ST-P12-07** — Tổng hợp kết quả xác nhận FR/NFR/metric MVP, cập nhật hạn chế/rủi ro còn lại; **deploy production chỉ thực hiện khi có xác nhận rõ ràng từ người dùng trong cùng phiên**. (Docs synthesis; đóng theo xác nhận Đại ca 2026-11-27.)
  - [x] **ST-P12-08** — Chuẩn hóa `ProblemDetails`, mã lỗi nghiệp vụ và hợp đồng lỗi cho các endpoint chính (đã bổ sung chuẩn hóa `ApiProblemCodes`/rate-limit code, fallback ProblemDetails dùng constant; đóng theo xác nhận Đại ca 2026-11-27, chờ bằng chứng test pass).
  - [x] **ST-P12-09** — Rà soát và hoàn thiện `Idempotency`/unique constraint xuyên suốt luồng (tạo, consume, resend, in-app) theo NFR-02 (xác nhận unique index; bổ sung race handling CreateInAppNotification + `Detach` repo base; thêm unit test race in-app; đóng theo xác nhận Đại ca 2026-11-27, chờ bằng chứng test pass).

### Phase 13 — Quản lý user & credential (`IdentityAccess`, `EndUser`)
- **Mục tiêu:** Cung cấp quản lý tài khoản/vai trò/credential trong app (sẵn sàng tích hợp IdP sau), phát `JwtBearer` cho đăng nhập và `IntegrationClient` (client credentials), luồng tự đặt lại mật khẩu, và quản lý hồ sơ `EndUser` nhận in-app theo thiết kế `docs/design-user-management.md`.
- **FR/NFR liên quan:** Bổ sung phạm vi PRD (quản lý user/credential, phát `JWT`, đặt lại mật khẩu, hồ sơ `EndUser`); FR-01, FR-15, FR-16, NFR-05, NFR-06, NFR-07.
- **UI (theo `docs/ux.md`, bổ sung):** `Đăng nhập` / `Login` (credential nội bộ), quên/đặt lại mật khẩu, quản trị tài khoản & vai trò, quản trị `IntegrationClient` (client credentials), quản trị hồ sơ `EndUser`.
- **Stories:**
  - [x] **ST-P13-01** — Cập nhật tài liệu liên quan (`docs/prd.md`, `docs/domain-glossary.md`, `docs/architecture.md`, `docs/ux.md`, `docs/deploy.md`, `docs/decisions.md`) và thiết kế/lập schema & migration trong module `IdentityAccess` cho tài khoản/vai trò, credential, client credentials `IntegrationClient`, `PasswordResetToken`, và hồ sơ `EndUser` (khóa theo định danh hệ thống nguồn).
  - [x] **ST-P13-02** — Triển khai quản trị tài khoản `SystemAdministrator`/`BusinessOperator`/`IntegrationClient`: tạo/sửa/khóa/mở khóa/xóa (theo chính sách), gán vai trò, lưu mật khẩu/secret an toàn (hash) và API bảo vệ `RBAC`.
  - [x] **ST-P13-03** — Triển khai quản lý client credentials cho `IntegrationClient` (cấp/rotate/vô hiệu hóa, không lộ secret sau khi tạo) và endpoint client credentials để phát `JwtBearer` theo cấu hình hiện có.
  - [x] **ST-P13-04** — Triển khai đăng nhập `AdminUI` bằng credential nội bộ (xác thực, phát `JWT`, claims/role) và tích hợp với `Đăng xuất`/guard/điều hướng hiện có.
  - [x] **ST-P13-05** — Triển khai luồng tự đặt lại mật khẩu: yêu cầu reset, tạo token/link một lần có hạn, gửi email, xác nhận và cập nhật mật khẩu; xử lý bảo mật cơ bản (không lộ thông tin nhạy cảm, chống lạm dụng ở mức khả thi).
  - [x] **ST-P13-06** — Triển khai quản lý hồ sơ `EndUser` (tạo/sửa/khóa/mở khóa, tra cứu theo định danh nguồn) và contract/port để module `Notification`/`InAppNotification` tham chiếu theo nghiệp vụ.
  - [x] **ST-P13-07** — Dựng `AdminUI` quản trị tài khoản & `IntegrationClient` (danh sách, tạo/sửa, khóa/xóa, gán vai trò, quản lý client credentials) theo `RBAC`, gồm trạng thái loading/empty/error/success.
  - [x] **ST-P13-08** — Dựng `AdminUI` luồng quên/đặt lại mật khẩu và màn hình quản lý hồ sơ `EndUser` (loading/empty/error/success).
  - [x] **ST-P13-09** — Hoàn thiện kiểm thử unit/integration/e2e liên quan quản lý user, phát `JWT` (login & client credentials), reset mật khẩu, hồ sơ `EndUser` và UI tương ứng.

### Phase 14 — Tích hợp `IdP` Keycloak (thay xác thực nội bộ)
- **Mục tiêu:** Tích hợp Keycloak làm nhà cung cấp danh tính chính, **thay thế** xác thực nội bộ hiện có: đăng nhập `AdminUI` qua OIDC Authorization Code + PKCE, `IntegrationClient` qua OAuth2 client credentials, API validate `JwtBearer` do Keycloak phát (RS256/JWKS, đúng issuer/audience của realm), `RBAC` ánh xạ từ Keycloak realm/client roles; `EndUser` cũng xác thực qua Keycloak. Keycloak đảm nhiệm quản lý người dùng/vai trò và đặt lại mật khẩu.
- **FR/NFR liên quan:** FR-21, FR-22, FR-23, FR-24, FR-25 (thay FR-17/18/19); NFR-05, NFR-06, NFR-10. Quyết định: DEC-010 (thay DEC-001/002/003/004/006; giữ DEC-005).
- **UI (theo `docs/ux.md`, cập nhật ở ST-P14-01):** đăng nhập chuyển hướng OIDC (redirect/callback), `Đăng xuất` end-session; gỡ/ẩn màn hình đăng nhập credential nội bộ và quên/đặt lại mật khẩu (do Keycloak đảm nhiệm).
- **Lưu ý thuật ngữ:** thuật ngữ `Keycloak`/`IdP`/`OIDC`/`Realm`/`Service Account`/`JWKS` đã được bổ sung vào `docs/domain-glossary.md` (tại ST-P14-01) — dùng đúng khi code/UI (CLAUDE.md §5).
- **Stories:** *(ST-P14-01 là story tài liệu/thiết kế — không có tầng test áp dụng; các story code 02→09 chưa triển khai)*
  - [x] **ST-P14-01** — Cập nhật tài liệu & thiết kế tích hợp: `docs/domain-glossary.md` (thêm `Keycloak`/`IdP`/`OIDC`/`Realm`/`Service Account`/`JWKS` + ghi chú superseded cho `IntegrationClientCredential`/`PasswordResetToken`, cập nhật `JwtBearer`/`Login`/`Logout`), `docs/architecture.md` (ghi chú superseded tại các điểm xác thực + **mục 8** thiết kế tích hợp Keycloak gồm **8.5 phạm vi di trú định danh/dữ liệu đã chốt**), `docs/ux.md` (luồng đăng nhập OIDC + đánh dấu màn quên/đặt lại mật khẩu & quản lý tài khoản/credential chuyển sang Keycloak), `docs/deploy.md` (service `keycloak`, realm/client, biến môi trường), `docs/decisions.md` (DEC-010). Phạm vi di trú định danh/dữ liệu đã chốt. *(Pure docs — không tầng test áp dụng.)*
  - [x] **ST-P14-02** — Dựng Keycloak trong `docker-compose` (dev): service `keycloak` (`quay.io/keycloak/keycloak:26.1`, `start-dev --import-realm`, host 8180→8080); realm `notification-system` với roles `SystemAdministrator`/`BusinessOperator`/`IntegrationClient`, client `admin-ui` (public + PKCE S256), client `integration-client` (confidential + service account, role `IntegrationClient`), user dev mẫu `sysadmin`/`operator`; realm JSON commit (`docker/keycloak/import/`) + README import/export reproducible; `.env.example` thêm biến Keycloak (DEC-011). *(Config infra — không tầng unit/integration/e2e áp dụng; xác minh bằng smoke test live, test tích hợp Keycloak thuộc ST-P14-09.)*
  - [x] **ST-P14-03** — Cấu hình API xác thực `JwtBearer` do Keycloak phát (RS256, JWKS của realm, đúng issuer/audience). Triển khai **dual-mode** (DEC-012, theo lựa chọn Đại ca): `KeycloakAuthenticationOptions` + `JwtBearerAuthenticationExtensions` phân nhánh Keycloak (RS256-only/JWKS/issuer/audience) ↔ HS256 nội bộ (giữ chuyển tiếp, gỡ ở ST-P14-08); realm thêm audience mapper (`aud=notification-system-api`); API dev bật Keycloak-mode qua compose/env. Test: unit `KeycloakAuthenticationOptionsTests`, integration `KeycloakJwtBearerIntegrationTests` (chấp nhận RS256 hợp lệ; từ chối thiếu token/sai issuer/sai audience/hết hạn/HS256). **3 tầng pass: Unit 217, Integration 107, E2E 32.** *(Ánh xạ realm roles → RBAC thuộc ST-P14-04; e2e đăng nhập Keycloak thật thuộc ST-P14-05/09.)*
  - [x] **ST-P14-04** — Ánh xạ Keycloak realm/client roles → vai trò nghiệp vụ `SystemAdministrator`/`BusinessOperator`/`IntegrationClient` áp vào `RBAC` hiện có. Thêm `KeycloakRoleClaimsMapper` (Infrastructure/Security): trích `realm_access.roles` + `resource_access.<client>.roles`, lọc đúng `RbacRoles.All` (bỏ role mặc định Keycloak), fail-safe khi JSON lỗi; gắn `OnTokenValidated` (nhánh Keycloak) thêm claim `ClaimTypes.Role` → RBAC hiện có (`IsInRole`/policy/handler) **không đổi** (DEC-013, FR-24). Test: unit `KeycloakRoleClaimsMapperTests` (8), integration `KeycloakRbacRoleMappingIntegrationTests` (5: realm role cho phép/từ chối đúng policy, client role nhận, role lạ bị bỏ). **3 tầng pass: Unit 225, Integration 112, E2E 36.** *(Chỉ ánh xạ role phía API; đăng nhập OIDC `AdminUI` thuộc ST-P14-05; test với Keycloak thật/Testcontainers thuộc ST-P14-09.)*
  - [x] **ST-P14-05** — Tích hợp `AdminUI` đăng nhập OIDC Authorization Code + PKCE (redirect, callback, lưu/refresh token, `Đăng xuất` end-session), thay đăng nhập credential nội bộ. Dùng thư viện `angular-auth-oidc-client@17.1.0` (DEC-014): `provideAuth` + `environment.ts`, `AuthService` facade bọc `OidcSecurityService` (`APP_INITIALIZER` xử lý callback, vai trò từ access token khớp DEC-013), guards async theo `isAuthenticated$`, `authInterceptor` lib + `apiErrorInterceptor` (401→đăng nhập lại); `LoginComponent` chuyển thành màn Loading/Error redirect (gỡ form credential), **gỡ** màn `ForgotPassword`/`ResetPassword` + `auth.models.ts`. Test: 58 unit/component (Karma/ChromeHeadless) gồm `keycloak-roles`/`auth.service`/`auth.guards`/`login.component`. *(Endpoint `/api/auth/*` backend gỡ ở ST-P14-08; e2e trình duyệt với Keycloak thật thuộc ST-P14-09; AdminUI chưa có harness e2e trình duyệt nên dùng component test.)*
  - [x] **ST-P14-06** — Tích hợp `IntegrationClient` lấy `JwtBearer` qua OAuth2 client credentials (service account) của Keycloak. Kết luận (DEC-017): luồng **không cần code sản phẩm mới** — hạ tầng đã đủ từ ST-P14-02/03/04 (client `integration-client` confidential + service account role `IntegrationClient`; API validate RS256/JWKS đúng issuer/audience; ánh xạ `realm_access.roles` → RBAC; `POST /api/notifications` yêu cầu policy `IntegrationClient`). Client tự lấy token trực tiếp từ Keycloak token endpoint (`grant_type=client_credentials`); API chỉ validate, **không** phát/proxy token. Phạm vi story = xác minh 3 tầng + tài liệu hoá (`deploy.md §2.1`). Test mới: unit `KeycloakRoleClaimsMapperTests` (+1 ca service account), integration `KeycloakClientCredentialsIntegrationTests` (3), e2e `KeycloakClientCredentialsE2ETests` (2) — tự chứa JWKS tĩnh RSA. **3 tầng pass: Unit 226, Integration 115, E2E 38.** *(Cơ chế cấp token client credentials nội bộ Superseded → gỡ code ở ST-P14-08; test với Keycloak thật/Testcontainers → ST-P14-09.)*
  - [x] **ST-P14-07** — `EndUser` xác thực qua Keycloak để truy xuất `InAppNotification`; liên kết `EndUserProfile` (DEC-005) với subject (sub) của Keycloak. Quy ước (DEC-018): thêm trường `KeycloakSubject` (claim `sub`, nullable/unique) trên `EndUserProfile` (glossary: *Định danh chủ thể Keycloak*), thiết lập qua đường quản trị `EndUserProfile` (`POST`/`PUT /api/admin/end-user-profiles` + kiểm tra trùng). Pull in-app: `InAppRecipientResolver` (Delivery.Application) phân giải token `sub` → `EndUserProfile(KeycloakSubject)` → `ExternalUserId` qua cổng `IEndUserProfileReferenceProvider.GetByKeycloakSubjectAsync`; lọc in-app theo `ExternalUserId` (không đổi cách dispatch lưu). Thiếu `sub`→401; chưa liên kết→403; hồ sơ **Locked→403** (Đại ca chọn). Use case in-app giữ nguyên (nhận `ExternalUserId`); in-app vẫn `RequireAuthorization()` + ownership qua resolver (không thêm vai trò `EndUser`). Migration `AddEndUserProfileKeycloakSubject` (reversible). Test mới: unit +9 (`EndUserProfileTests`/`EndUserProfileUseCaseTests` link+trùng, `InAppRecipientResolverTests`), integration +2 (`InAppNotificationsApiIntegrationTests`: chưa liên kết→403, Locked→403; đã seed hồ sơ liên kết), e2e +2 (`EndUserInAppKeycloakE2ETests`: EndUser token Keycloak pull đúng in-app; Locked→403) + cập nhật in-app integration/e2e seed hồ sơ liên kết. **3 tầng pass: Unit 235, Integration 117, E2E 40.** *(Đăng nhập EndUser qua Keycloak thật + client EndUser trong realm/Testcontainers → ST-P14-09.)*
  - [x] **ST-P14-08** — Ngừng dùng/gỡ cơ chế auth nội bộ bị thay thế theo DEC-010 (DEC-019). Gỡ toàn bộ code trong `IdentityAccess`: endpoint `/api/auth/*` + `/api/admin/users`; Application `UserAccounts`/`IntegrationClientCredentials`/`Authentication`/`PasswordReset` + port `Abstractions`; Domain `UserAccount`/`IntegrationClientCredential`/`PasswordResetToken`; Infrastructure `JwtTokenIssuer`/`Pbkdf2CredentialHasher`/`Email` + 3 repo + 3 EF config; bỏ `SeedDevelopmentData`. Migration `RemoveInternalAuthTables` drop 3 bảng (reversible). **Di trú:** không giữ bảng user nội bộ — `AuditLog.ActorUserId` lưu actor (`sub`/username) inline từ token (không FK `UserAccount`); không di trú hash mật khẩu/secret (cấp lại ở Keycloak, §8.5). **Giữ** nhánh VALIDATE HS256 (`ConfigureInternalHs256`) + `JwtOptions` cho chuyển tiếp/test (Đại ca chọn phương án hẹp — gỡ nhánh validate + đại tu ~35 test → ST-P14-09). Dọn kèm: policy rate-limit `"auth-strict"` chết + test `RateLimitingApiIntegrationTests`; cập nhật `OpenApiDocumentE2ETests` (mẫu ẩn danh `/api/auth/login`→`/`); chú thích glossary `UserAccount`/`IntegrationClientCredential`/`PasswordResetToken` ngừng dùng; cập nhật `architecture.md §8.4/§8.5`, `README`, `deploy.md`. **3 tầng pass: Unit 207, Integration 106, E2E 35** *(ca `IntegrationEventReceiveE2ETests` flaky RabbitMQ sẵn có, không liên quan; pass cô lập 896ms)*.
  - [ ] **ST-P14-09** — Hoàn thiện kiểm thử unit/integration/e2e (Testcontainers Keycloak) cho validate token, `RBAC` mapping, đăng nhập OIDC, client credentials, `EndUser`; cập nhật/thay các test auth nội bộ hiện có.

## 3. Trạng thái hiện tại
- **Phase đang làm:** (không có) — Phase 12 đã được Đại ca xác nhận đóng.
- **Story đang làm:** (không có).
- **Story tiếp theo đề xuất:** Phase 14 — ST-P14-09 (hoàn thiện kiểm thử unit/integration/e2e với **Testcontainers Keycloak thật** cho validate token/RBAC mapping/OIDC/client credentials/EndUser; **đại tu các test auth nội bộ còn lại sang Keycloak-mode và gỡ nhánh VALIDATE HS256** — xem Deferred Work). ST-P14-01→08 **đã xong**; ST-P14-09 **chưa triển khai**. Ngoài ra: cần bổ sung bằng chứng test/load/staging trước release production nếu Đại ca yêu cầu.
- **Chờ xác nhận test pass:** (không có, theo xác nhận đóng Phase 12 của Đại ca; vẫn còn rủi ro thiếu bằng chứng thực tế).
- **Tạm hoãn song song:** Không có.
- **Cập nhật lần cuối:** 2026-12-07 — **Sửa lỗi khởi động host `Worker` (DEC-020, lỗi có sẵn — không do ST-P14-08):** `Worker` (generic host, `ValidateOnBuild` ở Development) ném *"Unable to resolve `EndpointDataSource` while activating `AuthorizationPolicyCache`"* do module `IdentityAccess` đăng ký `AddAuthorization()` (dùng chung Api) kéo theo `AuthorizationPolicyCache` phụ thuộc `EndpointDataSource` vốn chỉ có ở web host. Fix host-local: đăng ký một `EndpointDataSource` rỗng trong **cả hai** generic host `Worker/Program.cs` và `Worker.Outbox/Program.cs` (worker không chạy middleware authorization → trơ). Xác minh: cả hai host qua `Build()` OK (chỉ dừng ở kết nối DB giả như kỳ vọng); không đụng Api/module/test. *(Trước đó, cùng ngày)* **Hoàn thành ST-P14-08 (gỡ cơ chế auth nội bộ — DEC-019):** gỡ toàn bộ code nội bộ trong `IdentityAccess` (endpoint `/api/auth/*` + `/api/admin/users`; Application `UserAccounts`/`IntegrationClientCredentials`/`Authentication`/`PasswordReset` + port `Abstractions`; Domain `UserAccount`/`IntegrationClientCredential`/`PasswordResetToken`; Infrastructure `JwtTokenIssuer`/`Pbkdf2CredentialHasher`/`Email` + 3 repo + 3 EF config; bỏ `SeedDevelopmentData`). Migration `RemoveInternalAuthTables` drop 3 bảng (reversible). Di trú: không giữ bảng user nội bộ (`AuditLog.ActorUserId` lưu actor inline từ token, không FK `UserAccount`); không di trú hash/secret (cấp lại ở Keycloak). **Phương án hẹp (Đại ca chọn):** giữ nhánh VALIDATE HS256 (`ConfigureInternalHs256`) + `JwtOptions` để ~35 test còn lại xanh; gỡ nhánh validate + đại tu test → ST-P14-09 (Deferred Work). Dọn kèm: policy rate-limit `"auth-strict"` chết + test `RateLimitingApiIntegrationTests`; `OpenApiDocumentE2ETests` đổi mẫu ẩn danh `/api/auth/login`→`/`. Cập nhật `domain-glossary.md` (chú thích 3 thuật ngữ ngừng dùng), `architecture.md §8.4/§8.5`, `README`, `deploy.md`. **3 tầng pass: Unit 207, Integration 106, E2E 35** *(`IntegrationEventReceiveE2ETests` flaky RabbitMQ sẵn có — không liên quan; pass cô lập 896ms)*. *(Trước đó)* 2026-12-04 — **Hoàn thành ST-P14-07 (EndUser xác thực qua Keycloak để pull InAppNotification; liên kết EndUserProfile ↔ sub):** quy ước (DEC-018, Đại ca chọn) thêm trường `KeycloakSubject` trên `EndUserProfile` (glossary bổ sung *Định danh chủ thể Keycloak*; migration `AddEndUserProfileKeycloakSubject` reversible, cột nullable + unique filtered index); thiết lập liên kết qua đường quản trị `EndUserProfile` (`POST`/`PUT` + kiểm tra trùng). Pull in-app: `InAppRecipientResolver` (Delivery.Application) phân giải token `sub` → `EndUserProfile(KeycloakSubject)` → `ExternalUserId` qua cổng cross-module `IEndUserProfileReferenceProvider.GetByKeycloakSubjectAsync`, rồi lọc in-app theo `ExternalUserId` (không đổi cách dispatch lưu in-app); thiếu `sub`→401, chưa liên kết→403, hồ sơ **Locked→403**. Use case in-app giữ nguyên (nhận `ExternalUserId`); endpoint chỉ điều phối + map HTTP; in-app vẫn `RequireAuthorization()` + ownership (không thêm vai trò `EndUser`). Cập nhật `architecture.md §8.3/§8.5` (chốt quy ước liên kết). Test mới: unit +9, integration +2, e2e +2 (+ cập nhật in-app integration/e2e seed hồ sơ liên kết). **3 tầng pass: Unit 235, Integration 117, E2E 40.** *(Đăng nhập EndUser qua Keycloak thật/Testcontainers → ST-P14-09; `IntegrationEventReceiveE2ETests` flaky sẵn có do đua RabbitMQ, không liên quan story.)* *(Trước đó)* **Hoàn thành ST-P14-06 (IntegrationClient lấy JwtBearer qua client credentials Keycloak):** kết luận (DEC-017) luồng dùng lại toàn bộ hạ tầng ST-P14-02/03/04 nên **không thêm code sản phẩm** — client tự lấy token trực tiếp từ Keycloak token endpoint (`grant_type=client_credentials`, `client_id=integration-client`), API chỉ validate RS256/JWKS + map `realm_access.roles` → RBAC (policy `IntegrationClient` ở `POST /api/notifications`). Phạm vi story = xác minh 3 tầng (test tự chứa, JWKS tĩnh RSA) + tài liệu hoá luồng vận hành (`deploy.md §2.1`). Test mới: unit `KeycloakRoleClaimsMapperTests` (+1 ca service account), integration `KeycloakClientCredentialsIntegrationTests` (3), e2e `KeycloakClientCredentialsE2ETests` (2). **3 tầng pass: Unit 226, Integration 115, E2E 38.** Sửa kèm: `RbacAuthorizationIntegrationTests` ép `Keycloak:Authority=""` để giữ HS256-mode (tránh `appsettings.Development.json`/DEC-015 lẫn vào output test). Cơ chế cấp token client credentials nội bộ Superseded → gỡ code ở ST-P14-08; Keycloak thật/Testcontainers → ST-P14-09. *(Trước đó)* **Gỡ màn `Tài khoản người dùng` khỏi AdminUI (DEC-016):** gỡ route `/user-accounts` + mục nav + `features/user-accounts/*` (component + `user-account-dialog` + `user-credentials-dialog` + spec) + `core/user-accounts/*` (service + models); quản lý user/vai trò & credential IntegrationClient chuyển hẳn sang **Keycloak Admin Console** (FR-24/FR-22). Cập nhật `ux.md` (sitemap/bảng mapping/§3.10) + `main-layout.component.spec`. Backend `/api/admin/users` còn tới ST-P14-08. *(Trước đó)* **Sửa lỗi runtime tích hợp OIDC (sau ST-P14-05):** bỏ `offline_access` khỏi `scope` (Keycloak trả 400 `not_allowed` cho SPA); `apiErrorInterceptor` chuyển từ auto-`authorize()` sang làm mới token + gọi lại một lần (sửa vòng lặp redirect khi API trả 401 cho token hợp lệ, có unit test `api-error.interceptor.spec`); thêm `src/Hosts/Api/appsettings.Development.json` bật Keycloak-mode cho API chạy cục bộ `dotnet run` (DEC-015). AdminUI: **63 unit/component test pass**. *(Trước đó)* **Hoàn thành ST-P14-05 (AdminUI đăng nhập OIDC + PKCE qua Keycloak):** thêm `angular-auth-oidc-client@17.1.0` (DEC-014); `provideAuth` đọc `src/environments/environment.ts` (authority realm, client `admin-ui`, PKCE/refresh, `secureRoutes=['/api']`); `AuthService` facade bọc `OidcSecurityService` (`APP_INITIALIZER` `initialize()` xử lý callback; `login()=authorize()`; `logout()=logoff()` end-session; vai trò từ access token qua `extractBusinessRoles` khớp DEC-013); guards async theo `isAuthenticated$`; interceptor `authInterceptor` (lib) + `apiErrorInterceptor` (401 `/api` → làm mới token + gọi lại, không lặp redirect). `LoginComponent` → màn Loading/Error redirect (gỡ form credential); **gỡ** `ForgotPassword`/`ResetPassword` + route + `auth.models.ts`; `MainLayout.onLogout` dùng end-session. `ng build` pass; **58 unit/component test (Karma/ChromeHeadless) pass** (mới: `keycloak-roles`/`auth.service`/`auth.guards`/`login.component`; cập nhật `main-layout` logout). Backend .NET không đổi (Unit 225/Integration 112/E2E 36). *(Endpoint `/api/auth/*` gỡ ở ST-P14-08; e2e trình duyệt Keycloak thật → ST-P14-09.)* *(Trước đó)* **Hoàn thành ST-P14-04 (ánh xạ Keycloak roles → RBAC):** thêm `KeycloakRoleClaimsMapper` (Infrastructure/Security) trích `realm_access.roles` + `resource_access.<client>.roles`, lọc đúng `RbacRoles.All` (bỏ role mặc định Keycloak), fail-safe khi JSON lỗi; `JwtBearerAuthenticationExtensions.ConfigureKeycloak` gắn `OnTokenValidated` thêm claim `ClaimTypes.Role` → RBAC hiện có (`IsInRole`/policy/handler) **không đổi** (DEC-013, FR-24). Test mới: 8 unit (`KeycloakRoleClaimsMapperTests`) + 5 integration (`KeycloakRbacRoleMappingIntegrationTests`, token RS256 tự chứa). **3 tầng pass: Unit 225, Integration 112, E2E 36.** *(Chỉ ánh xạ role phía API; đăng nhập OIDC `AdminUI` → ST-P14-05; test Keycloak thật/Testcontainers → ST-P14-09.)* *(Trước đó)* **Hoàn thành ST-P14-03 (API validate token Keycloak RS256/JWKS, dual-mode):** thêm `KeycloakAuthenticationOptions` (Infrastructure/Security) + refactor `JwtBearerAuthenticationExtensions` phân nhánh Keycloak (RS256-only, JWKS qua Authority, validate issuer/audience) ↔ HS256 nội bộ (giữ chuyển tiếp tới ST-P14-08), dùng chung `JwtBearerEvents`; realm thêm audience mapper (`aud=notification-system-api`) cho 2 client; service `api` dev bật Keycloak-mode (`Keycloak__Authority/Audience/RequireHttpsMetadata`) + `.env.example`. DEC-012 (Đại ca chọn dual-mode theo §8). Test mới: 5 unit + 6 integration (tự chứa, tiêm StaticConfigurationManager + khóa RSA). **3 tầng pass: Unit 217, Integration 107, E2E 32.** *(Trước đó)* **Hoàn thành ST-P14-02 (dựng Keycloak dev trong docker-compose):** thêm service `keycloak` (image 26.1, `start-dev --import-realm`, host 8180→8080, healthcheck, mount `docker/keycloak/import`); realm JSON reproducible (`docker/keycloak/import/notification-system-realm.json`) gồm 3 realm roles, client `admin-ui` (public+PKCE S256), client `integration-client` (confidential+service account), 2 user dev mẫu; `docker/keycloak/README.md` (import/export + lưu ý non-local); `.env.example` thêm biến Keycloak; DEC-011. Xác minh smoke test live (discovery/issuer OK, client credentials integration-client trả token có role `IntegrationClient`, Admin API xác nhận roles/clients/users), đã teardown container. Port đổi 8081→8180 do 8081 trùng dịch vụ khác trên máy. *(Trước đó)* **Hoàn thành ST-P14-01 (tài liệu & thiết kế tích hợp Keycloak, chưa code):** bổ sung 6 thuật ngữ Keycloak/IdP/OIDC/Realm/Service Account/JWKS vào `docs/domain-glossary.md` (+ ghi chú superseded cho credential/reset nội bộ, cập nhật JwtBearer/Login/Logout); thêm `docs/architecture.md` mục 8 (thiết kế tích hợp + **8.5 phạm vi di trú định danh/dữ liệu đã chốt**) và ghi chú superseded tại các điểm xác thực; cập nhật `docs/ux.md` (luồng đăng nhập OIDC, gỡ màn quên/đặt lại mật khẩu & quản lý tài khoản/credential nội bộ) và `docs/deploy.md` (service `keycloak`, biến môi trường Keycloak). Tick ST-P14-01 (pure docs — không tầng test áp dụng). *(Trước đó)* **Lập kế hoạch tích hợp IdP Keycloak (chỉ tài liệu, chưa code):** thêm Phase 14 (9 story ST-P14-01→09, tất cả chưa tick) thay xác thực nội bộ bằng Keycloak (OIDC/OAuth2, validate `JWT` RS256/JWKS, `RBAC` map từ Keycloak roles, `EndUser` qua Keycloak); cập nhật `docs/prd.md` (thêm FR-21→FR-25, đánh dấu FR-17/18/19 Superseded, cập nhật NFR-05, scope, mục Quyết định) và `docs/decisions.md` (DEC-010; đánh dấu DEC-001/002/003/004/006 Superseded, giữ DEC-005 Active). Chưa đụng code/glossary/architecture/ux/deploy (gộp vào ST-P14-01). *(Trước đó)* Reorg `Notification.Application` (không đổi hành vi): gom ports (`INotificationRepository`/`INotificationOutboxWriter`) vào `Notifications/Abstractions/` và tách `NotificationResponses.cs` thành response DTO theo feature (giữ `NotificationItemResponseDto` dùng chung ở gốc area) — khớp pattern IdentityAccess (DEC-009). Đã build + chạy đủ 3 tầng test pass (Unit 212, Integration 101, E2E 32). Không tick story mới. *(Trước đó)* Gom cross-module (không đổi hành vi): đưa `AppResult<T>`/`AppStatus` (union) vào `BuildingBlocks.SharedKernel.Application` và `ToHttpResult` vào `BuildingBlocks.SharedKernel.Api.AppResultHttpMapper`; xóa 7 file `<Module>AppResults.cs`, thay tham chiếu ở cả 7 module + test, Presentation dùng chung mapper qua `using static` (DEC-008). Chưa gộp `CallerContext`. Delta nhỏ: `detail` của Conflict ở IntegrationMessaging về câu chung (status/`code` không đổi; không test nào assert `detail`). Đã build + chạy đủ 3 tầng test pass (Unit 212, Integration 101, E2E 32). Không tick story mới. *(Trước đó)* Refactor module `IdentityAccess` (không đổi hành vi): tách file endpoint 722 dòng thành `Presentation/Endpoints` + `Presentation/Contracts`, gom cấu hình JWT vào `JwtOptions` dùng chung (DEC-006), gom boilerplate audit, dọn code chết, và chia `IdentityAccess.Application` thành folder/namespace con theo nghiệp vụ (`Authentication`/`PasswordReset`/`IntegrationClientCredentials`/`UserAccounts`) với namespace khớp folder (DEC-007). Đã build + chạy đủ 3 tầng test pass (Unit 212, Integration 101, E2E 32). Không tick story mới (đây là refactor, không phải story). *(Trước đó)* 2026-11-27 — Đại ca xác nhận đánh dấu Done Phase 12. Đã tick ST-P12-01..09; các story thiếu bằng chứng test/load/staging thực tế được ghi nhận tại Blocker/Risk log. **Chưa có xác nhận deploy production rõ ràng trong phiên; không deploy production.**

## 4. Deferred Work

| Việc bị hoãn | Hoãn từ (phase/story) | Lý do hoãn | Mốc quay lại |
|---|---|---|---|
| Gỡ nhánh VALIDATE HS256 (`ConfigureInternalHs256` + `JwtOptions`) và đại tu ~35 test integration/e2e (đang tự ký HS256) sang Keycloak-mode (RS256/JWKS) | ST-P14-08 (DEC-019) | Phương án hẹp (Đại ca chọn): gỡ cơ chế nội bộ trước, giữ nhánh validate để DoD 3 tầng pass; đại tu test thuộc phạm vi ST-P14-09, tránh phình scope (§10) | **ST-P14-09** |
| Bổ sung test integration cho rate-limit policy `"ingest"` (test `"auth-strict"` cũ đã xoá cùng endpoint `/api/auth/*`) | ST-P14-08 | Test rate-limit cũ nhắm endpoint đã gỡ; chưa có test cho policy còn lại | **ST-P14-09** (hoặc khi đụng tới rate-limit) |

> Nếu có việc hoãn phát sinh, **bắt buộc** thêm dòng mới ngay (việc gì, từ đâu, lý do, mốc quay lại). Nếu chưa xác định mốc: ghi **"chưa xác định, cần review lại trước khi release"**.

## 5. Quy tắc cập nhật file này

Sau khi hoàn thành bất kỳ story/hạng mục nào, phải tick checkbox tương ứng trong file này **TRƯỚC KHI** báo hoàn thành task cho người dùng. Nếu story/hạng mục chưa đủ test 3 tầng (unit/integration/e2e) liên quan đều pass (theo `docs/conventions.md`) thì **không được tick**, dù code đã chạy đúng.

Nếu trong lúc làm phát sinh việc cần hoãn lại, phải thêm ngay vào **Deferred Work**, không được bỏ qua âm thầm.

Nếu trong lúc làm phát sinh quyết định đáng ghi, phải thêm vào `docs/decisions.md` trước, rồi mới tick checklist/story ở đây.

Khi thay đổi phase/story đang làm, phải cập nhật mục **Trạng thái hiện tại** và ghi thời điểm cập nhật.

## 6. Blocker/Risk log

| Ngày | Phase/Story | Blocker/Risk | Tác động | Cần người dùng quyết định | Trạng thái |
|---|---|---|---|---|---|
| 2026-04-03 | Phase 0 / ST-P0-01 → ST-P0-08 | Blocker môi trường shell/CLI/Docker/Node (agent) ngăn tự xác minh. | Đại ca đã xác nhận xác minh và pass các hạng mục liên quan (unit + integration + e2e theo phạm vi áp dụng). | — | Resolved |
| 2026-04-03 | Phase 1 / ST-P1-01 → ST-P1-06 | Blocker môi trường shell/CLI/Docker/Node (agent) ngăn tự xác minh. | Đại ca đã xác nhận xác minh và pass các hạng mục liên quan (unit + integration + e2e theo phạm vi áp dụng). | — | Resolved |
| 2026-04-03 | Phase 2 / ST-P2-01 | Môi trường agent không chạy được `shell`/`.NET CLI`/Docker/Node để tự build/test. | Đại ca đã xác nhận kết quả pass unit + integration + e2e liên quan; đã tick Done theo DoD. | — | Resolved |
| 2026-04-03 | Phase 2 / ST-P2-02 | Môi trường agent không chạy được `shell`/`.NET CLI`/Docker/Node để tự build/test. | Đại ca đã xác nhận kết quả pass unit + integration + e2e liên quan; đã tick Done theo DoD. | — | Resolved |
| 2026-04-03 | Phase 2 / ST-P2-03 | Môi trường agent không chạy được `shell`/`.NET CLI`/Docker/Node để tự build/test. | Đại ca đã xác nhận kết quả pass unit + integration + e2e liên quan; đã tick Done theo DoD. | — | Resolved |
| 2026-04-03 | Phase 2 / ST-P2-04 | Môi trường agent không chạy được `shell`/`.NET CLI`/Docker/Node để tự build/test. | Đại ca đã xác nhận kết quả pass unit + integration + e2e liên quan; đã tick Done theo DoD. | — | Resolved |
| 2026-04-03 | Phase 2 / ST-P2-05 | Môi trường agent không chạy được `shell`/`.NET CLI`/Docker/Node để tự build/test. | Đại ca đã xác nhận kết quả pass unit + integration + e2e liên quan; đã tick Done theo DoD. | — | Resolved |
| 2026-04-03 | Phase 2 / ST-P2-06 | Môi trường agent không chạy được `shell`/`.NET CLI`/Docker/Node để tự build/test. | Đại ca đã xác nhận kết quả pass unit + integration + e2e liên quan; đã tick Done theo DoD. | — | Resolved |
| 2026-04-03 | Phase 3 / ST-P3-01 | Môi trường agent không chạy được `shell`/`.NET CLI`/Docker/Node để tự build/test. | Đại ca đã xác nhận kết quả pass unit + integration + e2e liên quan; đã tick Done theo DoD. | — | Resolved |
| 2026-04-03 | Phase 3 / ST-P3-02 | Môi trường agent không chạy được `shell`/`.NET CLI`/Docker/Node để tự build/test; chưa có EF Core migration cho `notifications`. | Đại ca đã xác nhận kết quả pass unit + integration + e2e liên quan; đã tick Done theo DoD. | — | Resolved |
| 2026-04-03 | Phase 3 / ST-P3-03 | Môi trường agent không chạy được `shell`/`.NET CLI`/Docker/Node để tự build/test; migration `AddNotifications` đã được cập nhật để bao gồm cột/index idempotency và `CreatedAt` (khi implement ST-P3-04). | Đại ca đã xác nhận kết quả pass unit + integration + e2e liên quan; đã tick Done theo DoD. | — | Resolved |
| 2026-04-03 | Phase 3 / ST-P3-04 | Môi trường agent không chạy được `shell`/`.NET CLI`/Docker/Node để tự build/test; migration `AddNotifications` đã được cập nhật thêm `CreatedAt`/index phục vụ lọc/truy vấn. | Đại ca đã xác nhận kết quả pass unit + integration + e2e liên quan; đã tick Done theo DoD. | — | Resolved |
| 2026-11-27 | Phase 12 / ST-P12-01..09 | Đại ca xác nhận đóng Phase 12 dù chưa có bằng chứng đầy đủ unit/integration/e2e/load/staging cho tất cả story. | Rủi ro regression/NFR chưa được chứng minh bằng số đo thực tế; có thể ảnh hưởng release production. | Cần Đại ca xác nhận khi muốn release/deploy production; nên bổ sung bằng chứng test/load/staging trước production. | Accepted |

> Agent phải ghi blocker/risk tại đây khi gặp vướng mắc cần quyết định; **không được tự quyết rồi im lặng**.
