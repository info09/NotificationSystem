# Báo cáo xác nhận FR/NFR/Metric MVP

> Tổng hợp theo `docs/prd.md`, `docs/status.md`, `docs/architecture.md`, `docs/deploy.md`, `docs/decisions.md`.  
> **Trạng thái:** Tổng hợp ST-P12-07 (docs synthesis). **Chưa có xác nhận chạy thực tế đầy đủ cho Phase 12.**  
> **Cập nhật:** 2026-11-27.

## 1. Phạm vi và cơ sở xác nhận

- **Mục tiêu:** Tổng hợp kết quả xác nhận FR-01→FR-20, NFR-01→NFR-10, success metrics MVP; cập nhật hạn chế/rủi ro còn lại; làm rõ điều kiện deploy production.
- **Nguồn xác nhận:**
  - `docs/status.md`: Phase 0-11 đã tick Done theo xác nhận Đại ca; Phase 12 chưa hoàn tất.
  - Code/artefact có trong repo (API, worker, outbox/inbox, retry/DLQ, email/in-app, AdminUI, config, observability, deploy/runbook, test/load scripts).
  - Báo cáo này **không thay thế** kết quả chạy test/load/staging thực tế.
- **Hạn chế xác nhận:** Môi trường agent hiện tại không chạy được Docker/.NET CLI/test/load/staging deploy. Các mục cần bằng chứng chạy thực tế được ghi **Chưa xác nhận thực tế**.

## 2. Xác nhận Functional Requirements

| FR | Trạng thái | Bằng chứng hiện có | Cần xác nhận thêm |
|---|---|---|---|
| FR-01 Tạo thông báo qua API | Đã triển khai; chờ regression P12 | `POST /api/notifications`, validation, JWT/RBAC, `IdempotencyKey`; Phase 3 Done | Chạy lại unit/integration/e2e liên quan sau thay đổi P12 |
| FR-02 Tiếp nhận Integration Event | Đã triển khai; chờ regression P12 | `POST /api/integration-events`, envelope chuẩn, truy vết; Phase 11 Done | Chạy lại test liên quan |
| FR-03 Transactional Outbox | Đã triển khai; chờ regression P12 | `OutboxMessage`, ghi cùng transaction DB, publisher; Phase 4 Done | Chạy lại test outbox/publish |
| FR-04 Publish/Route RabbitMQ | Đã triển khai; chờ regression P12 | Topology `notifications.topic`, queue email/inapp + DLQ, routing keys; Phase 4/5 | Chạy lại test integration topology/route |
| FR-05 Consume & Acknowledge | Đã triển khai; chờ regression P12 | Worker consume, manual ack sau xử lý an toàn, inbox/idempotency; Phase 5 | Chạy lại test consume/ack |
| FR-06 Quản lý trạng thái thông báo | Đã triển khai; chờ regression P12 | Lifecycle `Pending/Processing/Sent/Failed`, API truy vấn; Phase 3/5 | Chạy lại test trạng thái/query |
| FR-07 Xử lý nền & concurrency | Đã triển khai; chưa có số đo tải | BackgroundService worker, concurrency cấu hình, competing consumers; Phase 5 | Load/scale test thực tế (NFR-03) |
| FR-08 Retry lỗi tạm thời | Đã triển khai; chờ regression P12 | Retry tối đa 3 lần, exponential backoff + jitter, phân loại lỗi; Phase 6 | Chạy lại test retry |
| FR-09 DLQ & Resend | Đã triển khai; chờ regression P12 | DLQ, API/UI resend, resend idempotent, RBAC; Phase 6/9 | Chạy lại test DLQ/resend/e2e UI |
| FR-10 Idempotency & chống trùng | Đã triển khai; chờ xác nhận test | `MessageId` inbox unique, idempotency key create, resend idempotent, in-app unique `(NotificationId, RecipientUserId)` + race handling; Phase 3/5/6, ST-P12-09 | Đại ca xác nhận unit/integration/e2e liên quan |
| FR-11 Gửi Email Notification | Đã triển khai; chờ regression P12 | SMTP/Mailpit, `EmailProvider`, HTML/plain-text fallback, template render; Phase 7 | Chạy lại test email dispatch |
| FR-12 Gửi In-app Notification | Đã triển khai; chờ regression P12 | Lưu InApp, pull/polling, unread/read, `ReadStatus`; Phase 7 | Chạy lại test in-app/read |
| FR-13 Abstraction mở rộng kênh | Đã triển khai | Dispatcher/abstraction kênh; Phase 7 | Chỉ Email/InApp trong MVP |
| FR-14 Lịch sử & truy vết gửi thông báo | Đã triển khai; chờ regression P12 | `NotificationDeliveryLog`, `DeliveryAttempt`, API/UI truy vết; Phase 8 | Chạy lại test truy vết |
| FR-15 Logging & Health Check | Đã triển khai; chờ regression P12 | Serilog structured log, correlation, `/health`, `/health/ready`; Phase 2 | Smoke/staging + test liên quan |
| FR-16 Cấu hình quản trị & Admin UI | Đã triển khai; chờ regression P12 | CRUD Template/ChannelConfig/IntegrationEventRoute, AdminUI, RBAC; Phase 10 | Chạy lại test CRUD/UI |
| FR-17 Quản lý tài khoản & vai trò | Đã triển khai; chờ regression P12 | UserAccount CRUD/lock/unlock/delete, gán vai trò, RBAC; Phase 13 | Chạy lại test quản trị user |
| FR-18 Client credentials & phát JWT | Đã triển khai; chờ regression P12 | Credential create/rotate/revoke, client credentials token; Phase 13 | Chạy lại test auth/client credentials |
| FR-19 Đăng nhập nội bộ & đặt lại mật khẩu | Đã triển khai; chờ regression P12 | Login nội bộ, forgot/reset password, token một lần có hạn; Phase 13 | Chạy lại test login/reset |
| FR-20 Quản lý hồ sơ EndUser | Đã triển khai; chờ regression P12 | EndUserProfile CRUD/lock/unlock/lookup; Phase 13 | Chạy lại test EndUser profile |

## 3. Xác nhận Non-Functional Requirements

| NFR | Mục tiêu MVP | Trạng thái | Bằng chứng hiện có | Khoảng trống |
|---|---|---|---|---|
| NFR-01 Hiệu năng | p95 <200ms, p99 <500ms receipt; 50 req/s sustained; InApp e2e p95 <5s; Email e2e p95 <30s | Chưa xác nhận thực tế | k6 scripts `tests/LoadTests/k6/*` (ST-P12-03) | Chạy load test, ghi số đo, tuning |
| NFR-02 Độ tin cậy xử lý | At-least-once + idempotent; RPO=0 DB; 0 mất trạng thái | Có triển khai; chưa xác nhận đầy đủ | Outbox/Inbox/idempotency/unique constraint; Phase 4/5/6 | ST-P12-09 chưa xác nhận; cần regression pass |
| NFR-03 Khả năng mở rộng | Scale worker gần tuyến tính, 1→2 worker >=1.6x | Chưa xác nhận thực tế | Competing consumers; hướng dẫn đo trong k6 README | Chạy load test scale-out thực tế |
| NFR-04 Chịu lỗi & phục hồi | Retry 3 lần, DLQ, MTTR <30 phút | Có triển khai; chưa xác nhận vận hành | Retry/DLQ/Resend; runbook backup/migration/rollback | Smoke/staging verification |
| NFR-05 Bảo mật tối thiểu | JWT/RBAC, rate limit, CORS, che PII/secret, audit | Đã hardening; chờ xác nhận test | ST-P12-04: CORS, rate limit, auth-strict/ingest, audit, review log/secret | Chạy unit/integration test liên quan |
| NFR-06 Khả năng quan sát | Structured log, correlation, health checks, OTel cơ bản | Đã triển khai; chờ regression/smoke | Phase 2/Observability, `/health`, `/health/ready` | Smoke/staging + test liên quan |
| NFR-07 Tính nhất quán dữ liệu | DB source of truth, outbox/inbox, transaction/unique | Có triển khai; chờ xác nhận | Outbox/Inbox, unique constraints, transaction | ST-P12-09 chưa xác nhận |
| NFR-08 Khả năng bảo trì & kiểm thử | Unit/integration/e2e, load test, ~70% core coverage định hướng | Đang thực hiện | ST-P12-01/02/03 có artefact test/load; CI workflow có | Cần kết quả chạy test/coverage/load thực tế |
| NFR-09 Tính sẵn sàng/Uptime | 99% best effort dev/single-instance, RTO <30 phút | Chưa xác nhận vận hành | Docker compose, health checks, runbook | Staging verification/quan sát vận hành |
| NFR-10 Triển khai & môi trường | Docker Compose, CI/CD, env/secret management | Có artefact; chưa xác nhận staging | Compose dev/staging/prod, env examples, runbook, CI workflows | ST-P12-06 chưa xác minh staging thực tế |

## 4. Success Metrics MVP

| Metric | Mục tiêu | Trạng thái | Ghi chú |
|---|---:|---|---|
| Tỷ lệ thông báo hợp lệ đạt `Sent` | >=99% | Chưa xác nhận thực tế | Cần số liệu chạy thực tế/staging |
| Gửi trùng do idempotency vi phạm | 0 | Chưa xác nhận thực tế | Có cơ chế idempotency; cần regression/load xác nhận |
| Latency API tiếp nhận p95/p99 | <200ms/<500ms | Chưa xác nhận thực tế | Có k6 script; chưa có số đo |
| Throughput tiếp nhận sustained | >=50 req/s | Chưa xác nhận thực tế | Có k6 script; chưa có số đo |
| End-to-end p95 InApp/Email | <5s/<30s | Chưa xác nhận thực tế | Có k6 processing-e2e script; chưa có số đo |
| Lỗi tạm thời phục hồi sau <=3 retry | >=95% | Chưa xác nhận thực tế | Có retry policy; cần số liệu thực tế |
| Sự cố luồng gửi truy vết được | 100% trong 15 phút | Chưa xác nhận thực tế | Có correlation/log/health/truy vết; cần bài test vận hành |
| Scale 1→2 worker | >=1.6x | Chưa xác nhận thực tế | Cần load test scale-out |
| Artefact & CI gate | Đầy đủ, CI pass | Một phần | Có artefact/docs/CI; chưa có bằng chứng CI/test pass thực tế trong phiên này |

## 5. Tóm tắt trạng thái Phase 12 (liên quan ST-P12-07)

| Story | Trạng thái | Ghi chú |
|---|---|---|
| ST-P12-01 | Chưa tick Done | Cần hoàn thiện/chạy xác nhận integration tests luồng chính |
| ST-P12-02 | Chưa tick Done | Cần số đo coverage core modules (~70% định hướng) |
| ST-P12-03 | Chưa tick Done | Có k6 scripts; chưa có số đo load/tuning thực tế |
| ST-P12-04 | Chưa tick Done | Đã hardening; cần xác nhận test liên quan |
| ST-P12-05 | Chưa tick Done | Cần chuẩn hóa artefact/runbook deploy theo `docs/deploy.md` |
| ST-P12-06 | Chưa tick Done | Chưa xác minh staging theo checklist |
| ST-P12-07 | Tổng hợp hoàn tất (docs synthesis) | Báo cáo này là deliverable tổng hợp; không có test runtime riêng. Tick Done cần tuân thủ DoD trong `docs/status.md` và xác nhận của Đại ca |
| ST-P12-08 | Đã hoàn thiện, chờ xác nhận test | Chuẩn hóa `ApiProblemCodes`, fallback ProblemDetails/status code 429, rate-limit response dùng mã chuẩn; chờ Đại ca xác nhận unit/integration/e2e liên quan |
| ST-P12-09 | Đã hoàn thiện, chờ xác nhận test | Rà soát unique index/idempotency các luồng tạo/consume/resend/in-app; bổ sung race handling CreateInAppNotification + `Detach` repo base; thêm unit test race in-app; chờ Đại ca xác nhận unit/integration/e2e liên quan |

## 6. Hạn chế / Rủi ro còn lại

1. **Thiếu bằng chứng chạy thực tế Phase 12:** ST-P12-01..06 chưa có kết quả test/staging được xác nhận; P12-03 chưa có số đo load/tuning.
2. **Coverage chưa đo:** ST-P12-02 chưa có số đo coverage 5 core modules.
3. **Hiệu năng/scale chưa chứng minh:** NFR-01, NFR-03, các metric latency/throughput/scale chưa có benchmark thực tế.
4. **Staging chưa xác minh:** ST-P12-06 chưa thực hiện; chưa có smoke/e2e sau deploy staging.
5. **P12-08/P12-09 chờ xác nhận test:** ProblemDetails (ST-P12-08) và Idempotency/unique constraint (ST-P12-09) đã được hoàn thiện ở mức code/docs, nhưng chưa có bằng chứng unit/integration/e2e pass do Đại ca xác nhận.
6. **Bảo mật mức MVP:** Có JWT/RBAC/rate limit/CORS/audit cơ bản; chưa có WAF, secret manager tập trung, TLS/domain staging/prod chốt, SIEM/alerting chuyên dụng.
7. **Vận hành single-instance:** Uptime/HA production-grade ngoài phạm vi MVP; RTO phụ thuộc quy trình thủ công.
8. **Exactly-once với provider ngoài:** Không cam kết; hệ thống dựa trên at-least-once + idempotent.
9. **Rủi ro regression sau thay đổi P12:** Cần chạy lại bộ test liên quan trước khi chốt release.

## 7. Điều kiện deploy production

- **KHÔNG deploy production khi chưa có xác nhận rõ ràng từ Đại ca trong cùng phiên làm việc**, kể cả khi test pass.
- **Trong phiên hiện tại: chưa nhận được xác nhận deploy production rõ ràng từ Đại ca.** Agent không thực hiện deploy production.
- Trước khi deploy production cần tối thiểu: CI pass, ST-P12-01..06/08/09 có bằng chứng xác nhận phù hợp, staging verification (ST-P12-06) pass, backup/rollback plan rõ ràng, smoke test, và xác nhận rõ ràng của Đại ca trong cùng phiên.
