# Runbook: Backup, Migration, Rollback

Runbook vận hành cho Notification System theo `docs/deploy.md`. Áp dụng cho staging/production (Docker Compose, PostgreSQL, RabbitMQ, .NET 10).

## 0. Quy tắc bắt buộc

- **Không deploy production khi chưa có xác nhận rõ ràng từ người dùng trong cùng phiên làm việc.**
- Không commit secret/token/password/connection string thật.
- Không chạy lệnh có tác động dữ liệu/hạ tầng khi chưa có backup/restore point và quyền xác nhận phù hợp.

## 1. Pre-check

1. Xác nhận môi trường: `staging` hoặc `production`.
2. Xác nhận commit/tag/image đã pass CI (unit -> integration -> e2e theo pipeline).
3. Xác nhận file env trên server (`.env.staging`/`.env.production`) đầy đủ.
4. Kiểm tra host: Docker, dung lượng đĩa, trạng thái volume.
5. Kiểm tra backup gần nhất và khả năng restore.
6. Kiểm tra migration mới: có down-safe/rollback plan chưa.

Lệnh kiểm tra nhanh:

```powershell
docker compose -f docker/docker-compose.<env>.yml --env-file .env.<env> ps
docker compose -f docker/docker-compose.<env>.yml --env-file .env.<env> logs --tail=100 api worker
curl -f http://localhost:8080/health
curl -f http://localhost:8080/health/ready
```

## 2. Backup trước deploy/migration

Thực hiện trước mọi migration/deploy production; khuyến nghị cho staging.

### PostgreSQL backup

```powershell
$timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
docker exec notification-system-postgres pg_dump -U $env:DB_USER -d $env:DB_NAME -Fc -f /tmp/notification-$timestamp.dump
docker cp notification-system-postgres:/tmp/notification-$timestamp.dump ./backups/notification-$timestamp.dump
```

### Verify backup

```powershell
docker exec notification-system-postgres pg_restore --list /tmp/notification-$timestamp.dump | Select-Object -First 20
```

Lưu file backup vào vị trí an toàn, có quyền truy cập hạn chế, ghi lại tên file/checksum/thời gian.

### RabbitMQ

RabbitMQ trong MVP chủ yếu là hàng đợi/broker. Trước deploy, ghi nhận:
- queue depth, DLQ depth.
- có consumer đang chạy không.
- không purge queue/DLQ trừ khi có xác nhận và lý do rõ ràng.

## 3. Migration

### Danh sách DbContext/module

Áp dụng cho tất cả DbContext có migration mới:

- `NotificationDbContext` - `src/Modules/Notification/Infrastructure/Notification.Infrastructure.csproj`
- `TemplateConfigurationDbContext` - `src/Modules/TemplateConfiguration/Infrastructure/TemplateConfiguration.Infrastructure.csproj`
- `IntegrationMessagingDbContext` - `src/Modules/IntegrationMessaging/Infrastructure/IntegrationMessaging.Infrastructure.csproj`
- `DeliveryDbContext` - `src/Modules/Delivery/Infrastructure/Delivery.Infrastructure.csproj`
- `AdministrationDbContext` - `src/Modules/Administration/Infrastructure/Administration.Infrastructure.csproj`
- `IdentityAccessDbContext` - `src/Modules/IdentityAccess/Infrastructure/IdentityAccess.Infrastructure.csproj`

### Tạo migration (dev)

```powershell
dotnet ef migrations add <MigrationName> --context NotificationDbContext --project src/Modules/Notification/Infrastructure/Notification.Infrastructure.csproj --startup-project src/Hosts/Api/Api.csproj --output-dir Persistence/Migrations
```

### Áp dụng migration

Chạy từ thư mục gốc repo, với `ConnectionStrings__Database` trỏ đúng môi trường đích.

```powershell
dotnet ef database update --context NotificationDbContext --project src/Modules/Notification/Infrastructure/Notification.Infrastructure.csproj --startup-project src/Hosts/Api/Api.csproj
dotnet ef database update --context TemplateConfigurationDbContext --project src/Modules/TemplateConfiguration/Infrastructure/TemplateConfiguration.Infrastructure.csproj --startup-project src/Hosts/Api/Api.csproj
dotnet ef database update --context IntegrationMessagingDbContext --project src/Modules/IntegrationMessaging/Infrastructure/IntegrationMessaging.Infrastructure.csproj --startup-project src/Hosts/Api/Api.csproj
dotnet ef database update --context DeliveryDbContext --project src/Modules/Delivery/Infrastructure/Delivery.Infrastructure.csproj --startup-project src/Hosts/Api/Api.csproj
dotnet ef database update --context AdministrationDbContext --project src/Modules/Administration/Infrastructure/Administration.Infrastructure.csproj --startup-project src/Hosts/Api/Api.csproj
dotnet ef database update --context IdentityAccessDbContext --project src/Modules/IdentityAccess/Infrastructure/IdentityAccess.Infrastructure.csproj --startup-project src/Hosts/Api/Api.csproj
```

### Kiểm tra migration

```powershell
dotnet ef migrations list --context <DbContext> --project <Infrastructure.csproj> --startup-project src/Hosts/Api/Api.csproj
```

Xác nhận log exit code 0, schema/migration history đúng.

## 4. Deploy

### Staging

```powershell
docker compose -f docker/docker-compose.staging.yml --env-file .env.staging pull
docker compose -f docker/docker-compose.staging.yml --env-file .env.staging up -d
```

### Production

Chỉ thực hiện sau khi có xác nhận rõ ràng từ người dùng trong cùng phiên làm việc.

```powershell
docker compose -f docker/docker-compose.production.yml --env-file .env.production pull
docker compose -f docker/docker-compose.production.yml --env-file .env.production up -d
```

## 5. Smoke test sau deploy

1. `GET /health` trả 200.
2. `GET /health/ready` trả 200 (DB, RabbitMQ ready).
3. AdminUI tải được, login/CORS hoạt động.
4. API tạo/tra cứu Notification cơ bản hoạt động.
5. Worker không có lỗi kết nối nghiêm trọng; Outbox publish/consume bình thường.
6. Kiểm tra DLQ depth không tăng bất thường.

## 6. Rollback

### Khi nào rollback

- `/health` hoặc `/health/ready` fail kéo dài.
- Lỗi 5xx tăng, worker crash loop, không xử lý message.
- Migration gây lỗi ứng dụng/dữ liệu.
- Smoke test thất bại.

### Rollback ứng dụng

1. Chọn image/tag ổn định trước đó.
2. Cập nhật `IMAGE_TAG` trong env file tương ứng.
3. Chạy lại compose:

```powershell
docker compose -f docker/docker-compose.<env>.yml --env-file .env.<env> up -d
```

4. Kiểm tra `/health`, `/health/ready`, logs, queue/DLQ.

### Rollback migration

Chỉ khi migration có down-safe đã review.

```powershell
dotnet ef database update <PreviousMigration> --context <DbContext> --project <Infrastructure.csproj> --startup-project src/Hosts/Api/Api.csproj
```

Nếu migration không down-safe: không rollback DB mù; dùng forward fix hoặc restore từ backup theo kế hoạch đã xác nhận.

### Restore từ backup (chỉ khi có kế hoạch xác nhận)

```powershell
docker cp ./backups/notification-<timestamp>.dump notification-system-postgres:/tmp/restore.dump
docker exec notification-system-postgres pg_restore -U $env:DB_USER -d $env:DB_NAME --clean --if-exists /tmp/restore.dump
```

Restore có thể ảnh hưởng dữ liệu mới phát sinh; cần đánh giá RPO/RTO và thông báo liên quan.

## 7. Ghi nhận sau sự cố

- Thời gian, môi trường, commit/tag.
- Triệu chứng, tác động, nguyên nhân.
- Hành động đã làm (backup/migration/deploy/rollback/restore).
- Kết quả smoke test.
- Follow-up: cập nhật `docs/decisions.md` hoặc incident note nếu có thay đổi quy trình.