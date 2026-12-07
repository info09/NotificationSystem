# Load/Performance Tests (k6) - ST-P12-03

Kịch bản kiểm thử tải/hiệu năng cho Notification System, bám NFR-01 và NFR-03.

## Yêu cầu

- [k6](https://k6.io/docs/get-started/installation/)
- Hệ thống đang chạy (Docker Compose hoặc local): API, Worker, PostgreSQL, RabbitMQ.
- Tài khoản/credential có quyền phù hợp:
  - `IntegrationClient`: gọi `POST /api/notifications`, `POST /api/integration-events`.
  - `SystemAdministrator` hoặc `BusinessOperator`: poll `GET /api/notifications/{id}` cho kịch bản end-to-end.

## Biến môi trường

| Biến | Mặc định | Mô tả |
|---|---:|---|
| `BASE_URL` | `http://localhost:8080` | Base URL API |
| `ACCESS_TOKEN` | rỗng | JWT Bearer dùng cho request tạo. Nếu rỗng, script lấy token qua client credentials của Keycloak |
| `CLIENT_ID` | rỗng | ClientId của `Service Account` Keycloak (OAuth2 client credentials) — ví dụ `integration-client` |
| `CLIENT_SECRET` | rỗng | ClientSecret của client Keycloak tương ứng |
| `KEYCLOAK_TOKEN_URL` | `http://localhost:8180/realms/notification-system/protocol/openid-connect/token` | Token endpoint của `Realm` Keycloak (endpoint cấp token nội bộ `/api/auth/*` đã gỡ ở ST-P14-08/DEC-019) |
| `READ_ACCESS_TOKEN` | rỗng | JWT có quyền `NotificationRead` để poll trạng thái. Nếu rỗng, dùng `ACCESS_TOKEN` |
| `VUS` | `10` | Số virtual users |
| `DURATION` | `1m` | Thời gian chạy sustained load |
| `RAMP_UP` | `30s` | Thời gian ramp-up |
| `TARGET_RPS` | `50` | Mục tiêu request/s cho kịch bản tiếp nhận |

## Kịch bản

### 1. Tiếp nhận - Create Notification

Đo latency/throughput `POST /api/notifications`.

```powershell
k6 run -e BASE_URL=http://localhost:8080 -e CLIENT_ID=<clientId> -e CLIENT_SECRET=<clientSecret> tests/LoadTests/k6/receipt-notifications.js
```

Ngưỡng NFR-01:
- `http_req_duration{endpoint:create_notification}` p95 < 200ms, p99 < 500ms.
- `http_req_failed{endpoint:create_notification}` < 1%.
- Sustained >= 50 req/s (dev benchmark, tùy hạ tầng).

### 2. Tiếp nhận - Integration Event

Đo latency/throughput `POST /api/integration-events`.

```powershell
k6 run -e BASE_URL=http://localhost:8080 -e CLIENT_ID=<clientId> -e CLIENT_SECRET=<clientSecret> tests/LoadTests/k6/receipt-integration-events.js
```

Ngưỡng NFR-01:
- `http_req_duration{endpoint:receive_integration_event}` p95 < 200ms, p99 < 500ms.
- `http_req_failed{endpoint:receive_integration_event}` < 1%.

### 3. Xử lý end-to-end

Tạo Notification InApp rồi poll `GET /api/notifications/{id}` đến `Sent`.

```powershell
k6 run -e BASE_URL=http://localhost:8080 -e CLIENT_ID=<clientId> -e CLIENT_SECRET=<clientSecret> -e READ_ACCESS_TOKEN=<adminOrOperatorToken> tests/LoadTests/k6/processing-e2e.js
```

Ngưỡng tham chiếu NFR-01:
- `notification_e2e_ms` p95 < 5000ms cho InApp (điều kiện dev bình thường).
- Email end-to-end p95 < 30000ms (cần SMTP/Mailpit ổn định, không tính outage provider).

## Đánh giá NFR-03

NFR-03 cần xác minh scale worker gần tuyến tính:

1. Chạy kịch bản tiếp nhận với 1 worker instance, ghi nhận throughput xử lý/queue drain.
2. Tăng lên 2 worker instance (competing consumers), chạy lại cùng tải.
3. So sánh throughput xử lý: mục tiêu >= 1.6x khi không nghẽn DB/provider.

Ghi nhận kết quả vào báo cáo PR/ST-P12-03 (môi trường, cấu hình, số liệu, bottleneck, tuning).

## Tuning gợi ý

- API receipt: kiểm tra connection pool DB, middleware, payload size, logging/OTel overhead.
- Outbox/Worker: `RabbitMq`/Outbox polling interval, worker concurrency (mặc định 5/instance), DB index, transaction scope.
- End-to-end: kiểm tra queue backlog, retry/DLQ, SMTP latency (Email), dispatch idempotency.
- Hạ tầng: CPU/RAM Docker, PostgreSQL max connections, RabbitMQ prefetch/consumers.

## Lưu ý

- Không dùng dữ liệu/secret production.
- IdempotencyKey/MessageId trong script là duy nhất theo VU+iteration để đo đường tạo mới.
- Kết quả phụ thuộc môi trường dev/local; cần ghi rõ điều kiện chạy khi báo cáo.