# Decision Log — Nhật ký quyết định

## 1. Mục đích file
File này dùng để **tra cứu lý do ra quyết định** ("tại sao lúc đó lại chọn thế") khi quay lại dự án sau này.

- **KHÔNG** dùng để mô tả trạng thái hiện tại của dự án (xem `docs/status.md`).
- **KHÔNG** dùng để mô tả kiến trúc hệ thống (xem `docs/architecture.md`).

## 2. Quy tắc khi thêm 1 quyết định mới
Mỗi quyết định là một entry riêng trong mục **Log** (heading con để dễ tra cứu/link). Entry **bắt buộc** theo format sau:

- **ID & Ngày (hoặc STT):** Ví dụ `DEC-001` và ngày `YYYY-MM-DD` (hoặc STT tăng dần nếu không dùng ngày).
- **Bối cảnh (Context):** Vấn đề gì cần quyết định, tại sao phải quyết định vào thời điểm đó.
- **Các lựa chọn đã xem xét (Options considered):** Liệt kê các phương án đã cân nhắc, **kể cả phương án không chọn**, và lý do loại từng phương án.
- **Quyết định (Decision):** Chọn phương án nào — nêu rõ ràng trong 1 câu.
- **Lý do (Rationale):** Vì sao chọn phương án này; gắn với NFR/ràng buộc cụ thể trong `docs/prd.md` hoặc `docs/architecture.md` (nếu có), hoặc với mục tiêu/ràng buộc dự án.
- **Đánh đổi/Hệ quả (Trade-off):** Những gì bị mất, rủi ro phát sinh, hoặc chi phí phải chấp nhận khi chọn hướng này.
- **Trạng thái (Status):** `Active` hoặc `Superseded`.
  - Nếu có quyết định mới thay thế, **KHÔNG xóa** entry cũ: đổi `Status` thành `Superseded` và ghi rõ trỏ tới entry mới (ví dụ: `Superseded by DEC-00X`).
  - Entry thay thế nên tham chiếu ngược lại entry cũ trong phần Bối cảnh/Lý do khi phù hợp.

### Mẫu entry
```md
### DEC-XXX — <Tiêu đề ngắn gọn>
- **Ngày:** YYYY-MM-DD
- **Bối cảnh (Context):** ...
- **Các lựa chọn đã xem xét (Options considered):**
  - **Phương án A:** ... — *Loại vì:* ...
  - **Phương án B:** ... — *Chọn/Loại vì:* ...
- **Quyết định (Decision):** ...
- **Lý do (Rationale):** ... (tham chiếu `docs/prd.md`/`docs/architecture.md`: NFR/FR/ràng buộc liên quan nếu có)
- **Đánh đổi/Hệ quả (Trade-off):** ...
- **Trạng thái (Status):** Active
```

## 3. Ngưỡng khi nào cần ghi vào đây

### PHẢI ghi (bắt buộc)
- Chọn công nghệ/thư viện/framework/hạ tầng chính (ví dụ message broker, ORM, auth, observability stack, provider tích hợp).
- Thay đổi kiến trúc hoặc ranh giới module/lớp quan trọng (ví dụ thay đổi pattern, luồng xử lý, chiến lược lưu trữ/tích hợp).
- Thay đổi convention/quy ước đã thống nhất có ảnh hưởng đến cách viết code hoặc cấu trúc dự án.
- Chọn giải pháp cho một vấn đề có **nhiều cách làm hợp lý** (trade-off không hiển nhiên).
- Cố ý **không** áp dụng một best practice/common approach vì ràng buộc thực tế (thời gian, chi phí, phạm vi MVP, độ phức tạp, môi trường).

### KHÔNG cần ghi
- Tên biến/hàm/class cục bộ, cách đặt tên chi tiết không ảnh hưởng người khác.
- Format/style code đã được công cụ hoặc convention chung xử lý tự động.
- Chi tiết triển khai nhỏ, thuần cục bộ, không tạo precedent và không ảnh hưởng quyết định/thiết kế của người khác.

> Nguyên tắc: nếu người khác (hoặc chính bạn trong tương lai) có thể hỏi "vì sao lại làm như vậy?" và câu trả lời không hiển nhiên từ code/PRD/architecture hiện tại, hãy ghi vào đây.

## 4. Log

### DEC-001 — Quản lý user & credential tập trung tại `IdentityAccess` (Cách 1), sẵn sàng tích hợp IdP
- **Ngày:** 2026-04-03
- **Bối cảnh (Context):** Cần bổ sung chức năng quản lý user (tài khoản, vai trò, credential, hồ sơ nhận in-app) ngoài phạm vi PRD/status hiện tại; cần chọn ranh giới module và hướng phát triển lâu dài (IdP).
- **Các lựa chọn đã xem xét (Options considered):**
  - **Cách 1 — Tập trung trong `IdentityAccess`:** quản lý tài khoản/credential/phát `JWT`/reset mật khẩu và hồ sơ `EndUser` trong cùng module, `AdminUI` quản trị tập trung — *Chọn vì:* triển khai trọn bộ nhanh, nhất quán, thuận lợi tích hợp IdP sau.
  - **Cách 2 — Tách theo trách nhiệm:** `IdentityAccess` cho tài khoản/credential/`JWT`, module `Notification` cho hồ sơ `EndUser` — *Loại vì:* tách luồng dữ liệu/trải nghiệm quản trị, phối hợp nhiều hơn trong giai đoạn hiện tại.
- **Quyết định (Decision):** Tập trung quản lý user/credential và hồ sơ `EndUser` trong module `IdentityAccess` (Cách 1), với contract rõ để `Notification`/`InAppNotification` tham chiếu khi cần.
- **Lý do (Rationale):** Phù hợp kiến trúc Modular Monolith 1 developer, giảm trùng lặp và chuẩn bị điểm mở rộng IdP; bám mục tiêu bảo mật/phân quyền (NFR-05, FR-16, FR-01) trong `docs/prd.md` và ranh giới module trong `docs/architecture.md`.
- **Đánh đổi/Hệ quả (Trade-off):** `IdentityAccess` mở rộng trách nhiệm (bao gồm hồ sơ `EndUser` gắn nghiệp vụ nhận in-app), cần giữ contract/port rõ với module `Notification` để tránh coupling không kiểm soát.
- **Trạng thái (Status):** Superseded by DEC-010 (2026-12-03)

### DEC-002 — Quản lý credential trong app (hiện tại), hỗ trợ tích hợp IdP sau
- **Ngày:** 2026-04-03
- **Bối cảnh (Context):** Hệ thống cần cơ chế xác thực/quản trị tài khoản ngay trong MVP/mở rộng hiện tại, nhưng có nhu cầu tích hợp IdP/SSO trong tương lai.
- **Các lựa chọn đã xem xét (Options considered):**
  - **Tự quản lý credential trong app:** lưu/hash credential, cấp/phát token trong hệ thống — *Chọn vì:* đáp ứng nhu cầu hiện tại, chủ động vận hành.
  - **Tích hợp IdP/SSO ngay:** ủy thác danh tính/xác thực cho IdP — *Loại (hiện tại) vì:* chưa phải ưu tiên triển khai ngay; vẫn giữ làm hướng mở rộng.
- **Quyết định (Decision):** Hiện tại quản lý credential trong ứng dụng (DB/hash/luồng nội bộ), thiết kế abstraction để có thể tích hợp IdP/SSO về sau.
- **Lý do (Rationale):** Đáp ứng phạm vi và tiến độ mong muốn; tương thích định hướng bảo mật `JwtBearer`/`RBAC` (NFR-05) trong `docs/prd.md`.
- **Đánh đổi/Hệ quả (Trade-off):** Tăng phạm vi phát triển/vận hành bảo mật (lưu trữ, reset, rotate secret); cần thiết kế điểm mở rộng để giảm chi phí chuyển đổi sang IdP.
- **Trạng thái (Status):** Superseded by DEC-010 (2026-12-03)

### DEC-003 — `IntegrationClient` dùng client credentials do app quản lý để phát `JWT`
- **Ngày:** 2026-04-03
- **Bối cảnh (Context):** `IntegrationClient` cần cơ chế truy cập API an toàn; hệ thống đã có xác thực/validation `JwtBearer`.
- **Các lựa chọn đã xem xét (Options considered):**
  - **Client credentials (client id/secret) → phát `JWT`:** hệ thống quản lý credential và cấp token — *Chọn vì:* thống nhất với `JwtBearer`/`RBAC` hiện có, thuận lợi quản lý và mở rộng.
  - **API key/secret dài hạn gửi trực tiếp:** xác thực bằng khóa tĩnh — *Loại vì:* khác mô hình token hiện tại, khó chuẩn hóa claim/role và vòng đời như `JWT`.
- **Quyết định (Decision):** `IntegrationClient` sử dụng client id/secret do ứng dụng quản lý (cấp/rotate/vô hiệu hóa) để lấy `JWT` truy cập API.
- **Lý do (Rationale):** Tái sử dụng hạ tầng `JwtBearer` (ST-P1-01) và mô hình `RBAC` (NFR-05, FR-01) trong `docs/prd.md`/`docs/architecture.md`.
- **Đánh đổi/Hệ quả (Trade-off):** Cần cơ chế lưu hash/rotate secret và endpoint cấp token an toàn; phải kiểm soát rò rỉ secret và thu hồi hiệu lực.
- **Trạng thái (Status):** Superseded by DEC-010 (2026-12-03)

### DEC-004 — Đặt lại mật khẩu tự phục vụ qua link/token gửi email
- **Ngày:** 2026-04-03
- **Bối cảnh (Context):** Tài khoản `SystemAdministrator`/`BusinessOperator` cần cơ chế khôi phục truy cập khi quên mật khẩu.
- **Các lựa chọn đã xem xét (Options considered):**
  - **Tự đặt lại qua link/token gửi email:** người dùng yêu cầu và hoàn tất đặt lại bằng token một lần — *Chọn vì:* tự phục vụ, giảm phụ thuộc thao tác thủ công.
  - **Quản trị viên đặt mật khẩu mới/trả mật khẩu tạm trực tiếp:** xử lý thủ công trong app — *Loại vì:* không đáp ứng nhu cầu tự phục vụ đã chọn.
- **Quyết định (Decision):** Triển khai luồng đặt lại mật khẩu tự phục vụ bằng link/token (một lần, có hạn, gửi email) cho tài khoản quản trị/vận hành đăng nhập `AdminUI`.
- **Lý do (Rationale):** Tăng khả năng vận hành và trải nghiệm người dùng `AdminUI`; tận dụng hạ tầng email trong kiến trúc (FR-11/NFR-10, `docs/architecture.md`, `docs/deploy.md`).
- **Đánh đổi/Hệ quả (Trade-off):** Phụ thuộc cấu hình gửi email và cần kiểm soát bảo mật (token ngẫu nhiên, TTL, chống lạm dụng, không lộ thông tin tài khoản).
- **Trạng thái (Status):** Superseded by DEC-010 (2026-12-03)

### DEC-005 — Hồ sơ `EndUser` là thực thể lưu trong hệ thống, khóa theo định danh hệ thống nguồn
- **Ngày:** 2026-04-03
- **Bối cảnh (Context):** Cần khả năng quản lý người nhận `EndUser` cho `InAppNotification`; đồng thời phải xác định nguồn định danh và mô hình lưu trữ.
- **Các lựa chọn đã xem xét (Options considered):**
  - **Chỉ tham chiếu định danh từ hệ thống nguồn (không lưu hồ sơ quản trị):** nhẹ, tránh danh bạ nội bộ — *Loại (theo lựa chọn cuối) vì:* cần CRUD tạo/sửa/khóa hồ sơ `EndUser` trong hệ thống.
  - **Lưu hồ sơ `EndUser` trong hệ thống, khóa theo định danh nguồn:** có thực thể quản trị nhưng giữ liên kết nguồn — *Chọn vì:* đáp ứng yêu cầu quản lý và vẫn nhất quán với định danh từ hệ thống nguồn.
  - **Tự sinh id nội bộ làm khóa chính:** độc lập định danh — *Loại vì:* yêu cầu dùng định danh hệ thống nguồn làm khóa/liên kết chính.
- **Quyết định (Decision):** Quản lý hồ sơ `EndUser` như thực thể lưu trong hệ thống (tạo/sửa/khóa/mở khóa), sử dụng định danh từ hệ thống nguồn làm khóa chính/liên kết nghiệp vụ.
- **Lý do (Rationale):** Đáp ứng phạm vi quản lý được yêu cầu và hỗ trợ nghiệp vụ nhận `InAppNotification` (FR-12) trong `docs/prd.md`/`docs/architecture.md`, giữ truy vết với hệ thống nguồn.
- **Đánh đổi/Hệ quả (Trade-off):** Phát sinh dữ liệu hồ sơ nội bộ cần quản lý vòng đời/đồng bộ kỳ vọng với nguồn; cần quy ước rõ khi `EndUser` bị khóa ảnh hưởng luồng nhận/hiển thị in-app.
- **Trạng thái (Status):** Active

### DEC-006 — Gom đọc cấu hình JWT vào `JwtOptions` dùng chung (refactor `IdentityAccess`)
- **Ngày:** 2026-12-03
- **Bối cảnh (Context):** Khi refactor module `IdentityAccess`, phát hiện logic đọc cấu hình `JwtBearer` (chuỗi fallback `JWT_ISSUER`/`Jwt:Issuer`/`JwtBearer:Issuer`, tương tự cho audience/signing key, và lifetime) bị lặp ở hai nơi: `Infrastructure/Security/JwtTokenIssuer` (phát hành token) và `Presentation/JwtBearerAuthenticationExtensions` (kiểm tra token). Hai bản sao dễ lệch nhau và validate không đồng nhất (issuer/audience/key chỉ null-check ở issuer, whitespace-check ở bearer).
- **Các lựa chọn đã xem xét (Options considered):**
  - **Giữ nguyên hai bản sao:** không thêm type — *Loại vì:* tiếp tục lặp, rủi ro lệch cấu hình/validate.
  - **Dùng Options pattern (`IOptions<JwtOptions>` + `Bind`):** chuẩn .NET — *Loại (hiện tại) vì:* bearer validation cần giá trị đồng bộ ngay lúc đăng ký (`TokenValidationParameters`) và issuer là singleton đọc `IConfiguration` trong ctor; đưa về Options làm tăng độ phức tạp wiring mà không thêm lợi ích trong phạm vi refactor giữ-nguyên-hành-vi.
  - **Factory tĩnh `JwtOptions.FromConfiguration(IConfiguration)`:** một nơi gói chuỗi fallback + validate, trả record đã validate — *Chọn vì:* khử trùng lặp, validate nhất quán (IsNullOrWhiteSpace cho cả ba trường) với thông điệp lỗi giữ nguyên, rủi ro thấp, cả hai nơi dùng chung.
- **Quyết định (Decision):** Thêm `IdentityAccess.Infrastructure.Security.JwtOptions` (record) với factory `FromConfiguration`; `JwtTokenIssuer` và `JwtBearerAuthenticationExtensions` dùng chung factory này thay cho logic đọc lặp.
- **Lý do (Rationale):** Giảm trùng lặp và nguồn lỗi cấu hình bảo mật (NFR-05), giữ nguyên hành vi JWT hiện có (HS256, lifetime mặc định 60', ClockSkew 1'); bám chuẩn code `docs/conventions.md` (DRY, không hardcode secret, cấu hình qua env/secret store).
- **Đánh đổi/Hệ quả (Trade-off):** Validate ở `JwtTokenIssuer` chặt hơn trước một chút (whitespace bị coi là thiếu cấu hình, trước đây chỉ null); đây là thay đổi an toàn, không ảnh hưởng cấu hình hợp lệ hiện có.
- **Trạng thái (Status):** Superseded by DEC-010 (2026-12-03) — cơ chế `JWT` HS256 nội bộ ngừng dùng khi chuyển sang validate token Keycloak (RS256/JWKS).

### DEC-007 — Tách use case `IdentityAccess.Application` theo nghiệp vụ, namespace khớp folder
- **Ngày:** 2026-12-03
- **Bối cảnh (Context):** Toàn bộ use case/DTO/mapping của `IdentityAccess.Application` (ngoài `EndUserProfiles`) dồn trong một folder `UserAccounts` (~19 file) trộn 4 nghiệp vụ (quản trị tài khoản, đăng nhập, đặt lại mật khẩu, client credentials) → khó tracking.
- **Các lựa chọn đã xem xét (Options considered):**
  - **Chỉ chia folder, giữ namespace `...UserAccounts`:** rủi ro gần 0, không đụng test — *Loại vì:* folder không khớp namespace, gây lệch convention và vẫn khó điều hướng theo namespace.
  - **Chia folder + đổi namespace khớp folder:** `Authentication`, `PasswordReset`, `IntegrationClientCredentials`, `UserAccounts` — *Chọn vì:* đúng convention .NET, tracking rõ ràng; có đủ 3 tầng test làm lưới an toàn cho việc đổi namespace. (Đại ca chốt phương án này.)
- **Quyết định (Decision):** Chia `IdentityAccess.Application` thành các folder/namespace con theo nghiệp vụ: `UserAccounts` (CRUD tài khoản + DTO + mapping), `Authentication` (login), `PasswordReset` (request/confirm + hashing), `IntegrationClientCredentials` (cấp/rotate/revoke + issue token + DTO/mapping); tách DTO gộp trong `UserAccountDtos` và mapping credential (`IntegrationClientCredentialMapping`) theo đúng nghiệp vụ. Giữ nguyên hành vi, API và tên nghiệp vụ theo `docs/domain-glossary.md`.
- **Lý do (Rationale):** Tăng khả năng bảo trì/điều hướng (NFR-08, `docs/conventions.md` mục 2 về tổ chức theo Clean Architecture/nghiệp vụ); các tên nghiệp vụ không đổi, chỉ tổ chức lại vật lý + namespace kỹ thuật.
- **Đánh đổi/Hệ quả (Trade-off):** Đổi namespace kéo theo cập nhật `using` ở Presentation, Infrastructure và một số file test; đã build + chạy đủ 3 tầng test xác nhận không đổi hành vi. Tên folder `Authentication`/`PasswordReset` là nhóm kỹ thuật (không phải thực thể glossary), bám sát `JwtBearer`/`PasswordResetToken`.
- **Trạng thái (Status):** Active

### DEC-008 — Gom `AppResult`/`AppStatus`/`ToHttpResult` dùng chung vào `SharedKernel`
- **Ngày:** 2026-12-03
- **Bối cảnh (Context):** Cả 7 nhóm nghiệp vụ (IdentityAccess, Notification, Administration, IntegrationMessaging, TemplateConfiguration, Delivery/`DeliveryHistory`, Delivery/`InAppNotification`) đều có một cặp `<Module>AppResult<T>` + `<Module>AppStatus` gần như giống hệt (vỏ record `(Status, Value, ValidationErrors)` + factory `Ok/Created/Validation/NotFound/...`), chỉ khác tập giá trị enum; và mỗi Presentation có một bản `ToHttpResult<T>` map status→HTTP gần như trùng nhau (Delivery có 2 bản). → Trùng lặp xuyên module, dễ lệch khi sửa.
- **Các lựa chọn đã xem xét (Options considered):**
  - **Giữ nguyên mỗi module một bản:** độc lập bounded context, tránh coupling tầng Application — *Loại (theo lựa chọn của Đại ca) vì:* còn trùng lặp đáng kể ở 7 module.
  - **Generic `AppResult<TStatus,T>` giữ enum riêng mỗi module:** bỏ vỏ trùng nhưng vẫn phải tự map HTTP — *Loại vì:* thêm type-parameter + indirection, lợi ích mỏng.
  - **Một `AppResult<T>` + `AppStatus` (union) + `AppResultHttpMapper` dùng chung trong `SharedKernel`:** *Chọn vì:* khử trùng lặp triệt để, một nơi map HTTP nhất quán. (Đại ca chốt phương án này.)
  - **Chỗ đặt `ToHttpResult`:** đã chốt đặt trong `SharedKernel` (không tạo project `BuildingBlocks/Web` mới) vì `SharedKernel` đã kéo AspNetCore transitively qua `BuildingBlocks.Observability`.
- **Quyết định (Decision):** Thêm `BuildingBlocks.SharedKernel.Application.AppResult<T>` + `AppStatus` (union: `Ok, Created, ValidationError, NotFound, Conflict, Unauthorized, Forbidden`) và `BuildingBlocks.SharedKernel.Api.AppResultHttpMapper.ToHttpResult<T>(…)`; xóa 7 file `<Module>AppResults.cs`, thay toàn bộ tham chiếu trong 7 module (src + test) và các Presentation dùng chung mapper qua `using static`. **Chưa** gộp `CallerContext` (IdentityAccess/Notification/Administration giữ nguyên) — để đợt sau nếu cần.
- **Lý do (Rationale):** Giảm trùng lặp và nguồn lệch (DRY, `docs/conventions.md`); giữ nguyên hành vi (route, status code, mã `code` ProblemDetails, claim, schema). `AppResult`/`AppStatus` thuần (không lệ thuộc AspNetCore) nên tầng Application không bị web hóa; chỉ `AppResultHttpMapper` dùng AspNetCore. Đều là khái niệm kỹ thuật → không đụng `docs/domain-glossary.md`.
- **Đánh đổi/Hệ quả (Trade-off):** (1) `AppStatus` là enum union nên mỗi module "thấy" nhiều trạng thái/factory hơn mức nó dùng (chấp nhận, nhất quán với `ApiProblemCodes` vốn đã gom đủ mã). (2) Delta hành vi duy nhất: `detail` của `Conflict` ở IntegrationMessaging đổi từ "The requested operation conflicts with the current state." sang câu chung "The request conflicts with the current state of the resource." — `statusCode` (409) và `code` (`conflict`) không đổi; không test nào assert chuỗi `detail`. Đã build + chạy đủ 3 tầng test pass (Unit 212, Integration 101, E2E 32).
- **Trạng thái (Status):** Active

### DEC-009 — Reorg `Notification.Application`: gom ports vào `Abstractions/`, tách response DTO theo feature
- **Ngày:** 2026-12-03
- **Bối cảnh (Context):** `Notification.Application` đã chia use case theo feature-folder (`CreateNotification`/`GetNotificationById`/`GetNotifications`) nhưng còn 2 điểm chưa nhất quán với `IdentityAccess.Application` (DEC-007): ports (`INotificationRepository`, `INotificationOutboxWriter`) nằm loose ở gốc `Notifications/`, và 3 response DTO gộp trong một file `NotificationResponses.cs` dù `CreateNotificationResponseDto`/`GetNotificationsResponseDto` chỉ thuộc riêng 1 feature.
- **Các lựa chọn đã xem xét (Options considered):**
  - **Giữ nguyên:** đã đủ dùng — *Loại vì:* lệch pattern đã chốt cho IdentityAccess, ports/DTO khó điều hướng.
  - **Bỏ luôn lớp wrapper `Notifications/`, đưa area lên gốc Application:** sát IdentityAccess hơn — *Loại vì:* module chỉ có 1 bounded context; đổi namespace diện rộng, giá trị thấp, rủi ro cao.
  - **Gom ports vào `Notifications/Abstractions/` + tách response DTO về feature-folder, giữ helper dùng chung ở gốc area:** *Chọn vì:* nhất quán với IdentityAccess (`Abstractions/`, DTO cạnh area), churn vừa phải, rủi ro thấp. (Đại ca duyệt.)
- **Quyết định (Decision):** (1) Chuyển `INotificationRepository`, `INotificationOutboxWriter` sang `Notifications/Abstractions/` (namespace `Notification.Application.Notifications.Abstractions`); thêm `using` tại các consumer (use case, Infrastructure, Hosts Api/Worker, test). (2) Tách `NotificationResponses.cs`: `CreateNotificationResponseDto`→`CreateNotification/`, `GetNotificationsResponseDto`→`GetNotifications/`, `NotificationItemResponseDto` (dùng chung) giữ ở gốc `Notifications/`. Helper cross-feature (`NotificationDto`/`NotificationMapper`/`NotificationParsing`/`NotificationAccess`/`NotificationCallerContext`) giữ ở gốc area. Chưa đụng `CallerContext` xuyên module.
- **Lý do (Rationale):** Nhất quán tổ chức tầng Application giữa các module (`docs/conventions.md` mục 2); thuần đổi vị trí + namespace kỹ thuật, tên nghiệp vụ không đổi (không đụng `domain-glossary.md`), giữ nguyên hành vi/API.
- **Đánh đổi/Hệ quả (Trade-off):** Thêm `using ...Abstractions;` ở ~16 file (gồm Hosts + test) và sửa vài tham chiếu đủ-tên trong `NotificationWorker`. Đã build + chạy đủ 3 tầng test pass (Unit 212, Integration 101, E2E 32), không đổi hành vi.
- **Trạng thái (Status):** Active

### DEC-010 — Tích hợp `IdP` Keycloak làm nhà cung cấp danh tính chính, thay xác thực nội bộ
- **Ngày:** 2026-12-03
- **Bối cảnh (Context):** Hệ thống hiện tự quản lý danh tính/credential trong app (DEC-001/002/003/004) và tự phát `JWT` HS256 nội bộ (DEC-006): quản lý tài khoản/vai trò, đăng nhập credential nội bộ cho `AdminUI`, client credentials nội bộ cho `IntegrationClient`, tự đặt lại mật khẩu qua token email. Đại ca quyết định đưa vào một `IdP` Keycloak và tích hợp hệ thống với nó.
- **Các lựa chọn đã xem xét (Options considered):**
  - **Giữ auth nội bộ, chỉ thêm Keycloak như tùy chọn federation/SSO:** vẫn duy trì cả hai cơ chế — *Loại vì:* Đại ca muốn **thay thế hoàn toàn** auth nội bộ, tránh chi phí duy trì song song hai cơ chế và nguồn lệch bảo mật.
  - **Thay thế hoàn toàn bằng Keycloak (OIDC/OAuth2), Keycloak quản lý người dùng/vai trò/mật khẩu:** *Chọn vì:* chuẩn hóa xác thực/ủy quyền theo chuẩn mở, giảm bề mặt bảo mật tự xây. (Đại ca chốt: "Thay thế hoàn toàn", "Keycloak quản lý", `EndUser` cũng qua Keycloak.)
- **Quyết định (Decision):** Tích hợp Keycloak làm `IdP` chính thay xác thực nội bộ: `AdminUI` đăng nhập OIDC Authorization Code + PKCE; `IntegrationClient` dùng OAuth2 client credentials (service account); API validate `JwtBearer` do Keycloak phát (RS256, JWKS của realm, đúng issuer/audience); `RBAC` ánh xạ từ Keycloak realm/client roles sang `SystemAdministrator`/`BusinessOperator`/`IntegrationClient`; `EndUser` xác thực qua Keycloak. Quản lý người dùng/vai trò và đặt lại mật khẩu do Keycloak đảm nhiệm. Giữ `EndUserProfile` (DEC-005) làm dữ liệu nghiệp vụ, liên kết theo subject (sub) của Keycloak.
- **Lý do (Rationale):** Chuẩn hóa theo OIDC/OAuth2, giảm trách nhiệm bảo mật tự xây (lưu hash, rotate secret, token reset), dễ mở rộng SSO/liên kết danh tính; bám NFR-05 trong `docs/prd.md`.
- **Đánh đổi/Hệ quả (Trade-off):** Phụ thuộc hạ tầng Keycloak (thêm service vào `docker-compose`/deploy, quản lý realm/client); cần di trú định danh/dữ liệu người dùng và viết lại luồng đăng nhập cùng bộ test auth; cơ chế `JWT` HS256 nội bộ ngừng dùng. **Supersedes DEC-001, DEC-002, DEC-003, DEC-004, DEC-006** (DEC-005 giữ **Active**). Kế hoạch chi tiết: Phase 14 (`docs/status.md`), FR-21→FR-25 (`docs/prd.md`); thiết kế tích hợp & **phạm vi di trú định danh/dữ liệu đã chốt** tại `docs/architecture.md` mục 8 (8.5); thuật ngữ `Keycloak`/`IdP`/`OIDC`/`Realm`/`Service Account`/`JWKS` đã bổ sung `docs/domain-glossary.md`. **Hiện mới lên kế hoạch, chưa triển khai code.**
- **Trạng thái (Status):** Active

### DEC-011 — Keycloak dev chạy `start-dev --import-realm` với realm JSON commit (dev-only), port host 8180
- **Ngày:** 2026-12-03
- **Bối cảnh (Context):** ST-P14-02 cần dựng `Keycloak` trong `docker-compose` (dev) sao cho realm (roles + client `admin-ui` public/PKCE + client `integration-client` confidential/service account) **tái lập được** giữa các lần dựng, phục vụ các story sau (validate token, đăng nhập OIDC, test).
- **Các lựa chọn đã xem xét (Options considered):**
  - **`start-dev --import-realm` + realm JSON commit trong repo:** import tự động khi container khởi tạo, realm nằm trong version control → *Chọn vì:* reproducible, không cần thao tác tay, phù hợp dev và test (Testcontainers nạp cùng realm ở ST-P14-09).
  - **Khởi tạo realm thủ công qua Admin Console:** *Loại vì:* không reproducible, dễ lệch giữa máy/CI.
  - **Dùng build tối ưu `start` + DB riêng cho Keycloak ngay ở dev:** *Loại (hiện tại) vì:* thừa cho dev; `start` + TLS + DB bền vững để dành staging/production (story sau), ngoài phạm vi ST-P14-02.
  - **Port host:** mặc định đề xuất 8081 **đụng** dịch vụ khác trên máy Đại ca → chuyển **8180** (cổng nội bộ container giữ 8080); đổi được trong compose nếu trùng.
- **Quyết định (Decision):** Service `keycloak` (image `quay.io/keycloak/keycloak:26.1`) chạy `start-dev --import-realm`, mount `docker/keycloak/import/*.json` (realm `notification-system`). Realm JSON commit trong repo với **giá trị dev-only** (secret `integration-client` mẫu, mật khẩu user mẫu `sysadmin`/`operator`). Port host **8180→8080**. Cơ chế export reproducible + lưu ý staging/production ghi tại `docker/keycloak/README.md`.
- **Lý do (Rationale):** Reproducible, một lệnh `docker compose up` ra realm đầy đủ; tách bạch dev vs non-dev (không commit secret thật, không dùng `start-dev`/import cho prod). Bám `docs/deploy.md` (không commit secret thật; `.env.example` chỉ giá trị giả).
- **Đánh đổi/Hệ quả (Trade-off):** (1) Realm JSON chứa credential **dev-only** trong repo — chấp nhận cho dev (tương tự `JWT_SIGNING_KEY` mẫu trong `.env.example`), **cấm** dùng non-local. (2) `start-dev` không dành cho production → staging/prod cần cấu hình riêng (TLS, DB bền vững, `start`) ở story sau. (3) Default import chỉ chạy khi realm chưa tồn tại; sửa realm ở dev cần recreate container để nạp lại.
- **Xác minh:** Smoke test live (không tầng unit/integration/e2e nào áp dụng ở story config này — test tích hợp Keycloak thuộc ST-P14-09): `docker compose up keycloak` → OIDC discovery 200 (issuer `.../realms/notification-system`); `integration-client` lấy token qua client credentials, token chứa realm role `IntegrationClient`; Admin API xác nhận roles `SystemAdministrator`/`BusinessOperator`/`IntegrationClient`, client `admin-ui` (public, standardFlow, PKCE S256, redirect `http://localhost:4200/*`) và user `sysadmin`/`operator`. Đã teardown container sau kiểm tra.
- **Trạng thái (Status):** Active

### DEC-012 — Xác thực dual-mode: validate token Keycloak (RS256/JWKS) khi cấu hình, giữ HS256 nội bộ cho giai đoạn chuyển tiếp
- **Ngày:** 2026-12-03
- **Bối cảnh (Context):** ST-P14-03 cần API validate token do Keycloak phát (RS256/JWKS, đúng issuer/audience) thay HS256 nội bộ (FR-23). Toàn bộ test hiện có và login nội bộ đang dùng token HS256; `docs/architecture.md` mục 8.5 chốt lộ trình **validate song song → gỡ cơ chế nội bộ ở ST-P14-08 → đại tu test ở ST-P14-09**. Tiêu đề story ("thay HS256") và lộ trình 8.5 ("song song") khác nhau về cách làm → theo CLAUDE.md §8 đã hỏi và Đại ca chọn **dual-mode chuyển tiếp**.
- **Các lựa chọn đã xem xét (Options considered):**
  - **Hard replace ngay (Keycloak-only):** API chỉ chấp nhận RS256 — *Loại vì:* kéo ST-P14-08 (gỡ login nội bộ) và ST-P14-09 (đại tu toàn bộ test auth) vào story này, phá DoD hiện tại, lệch scope (§10).
  - **Dual-mode theo cấu hình (Đại ca chọn):** có `Keycloak:Authority` → validate RS256/JWKS/issuer/audience (chỉ RS256); không có → HS256 nội bộ (giữ chuyển tiếp). dev/prod bật Keycloak-mode qua compose/env; test giữ HS256 → test cũ vẫn xanh.
- **Quyết định (Decision):** Thêm `IdentityAccess.Infrastructure.Security.KeycloakAuthenticationOptions.FromConfiguration` (trả null khi chưa cấu hình → chế độ HS256). `JwtBearerAuthenticationExtensions` phân nhánh: `ConfigureKeycloak` (Authority/MetadataAddress/RequireHttpsMetadata, `TokenValidationParameters` RS256-only qua `ValidAlgorithms`, validate issuer=Authority và audience nếu cấu hình) / `ConfigureInternalHs256` (giữ nguyên hành vi cũ), dùng chung `JwtBearerEvents` (ProblemDetails 401/403). Realm thêm **audience mapper** (`aud=notification-system-api`) cho cả hai client. Service `api` dev set `Keycloak__Authority`/`Keycloak__Audience`/`Keycloak__RequireHttpsMetadata=false`; `.env.example` bổ sung các biến tương ứng.
- **Lý do (Rationale):** Đạt FR-23 và DoD ngay (test HS256 hiện có không đổi), đúng lộ trình 8.5, không lan sang ST-P14-08/09; `KeycloakAuthenticationOptions` là khái niệm kỹ thuật (không đụng glossary nghiệp vụ).
- **Đánh đổi/Hệ quả (Trade-off):** Tồn tại tạm hai cơ chế validate (HS256 gỡ ở ST-P14-08). Ánh xạ vai trò từ `realm_access.roles` của Keycloak sang `RBAC` **chưa** làm ở story này (thuộc ST-P14-04) — ST-P14-03 chỉ validate chữ ký/issuer/audience/hạn. Test RS256 tự chứa (tiêm `StaticConfigurationManager` với khóa RSA, không gọi Keycloak thật); test với Keycloak thật (Testcontainers) thuộc ST-P14-09.
- **Xác minh:** Unit (`KeycloakAuthenticationOptionsTests`) + integration (`KeycloakJwtBearerIntegrationTests`: chấp nhận RS256 đúng issuer/audience; từ chối thiếu token, sai issuer, sai audience, hết hạn, và token HS256) pass; test HS256 nội bộ (`RbacAuthorizationIntegrationTests`, login/e2e hiện có) vẫn pass.
- **Trạng thái (Status):** Active

### DEC-013 — Ánh xạ Keycloak realm/client roles → vai trò nghiệp vụ RBAC qua claim transformation trong `OnTokenValidated`
- **Ngày:** 2026-12-04
- **Bối cảnh (Context):** ST-P14-04 cần ánh xạ realm/client roles của token Keycloak sang vai trò nghiệp vụ `SystemAdministrator`/`BusinessOperator`/`IntegrationClient` áp vào `RBAC` hiện có (FR-24). `RBAC` hiện dùng `RbacRoleAuthorizationHandler` dựa trên `ClaimsPrincipal.IsInRole` (đọc claim `ClaimTypes.Role`). Token Keycloak không phát role dạng `ClaimTypes.Role` phẳng mà lồng trong `realm_access.roles` (realm roles) và `resource_access.<client>.roles` (client roles) → nếu không ánh xạ, mọi request Keycloak sẽ 403. `docs/architecture.md` mục 8 chốt: **giữ nguyên RBAC/endpoint hiện có, chỉ đổi nguồn roles sang Keycloak**.
- **Các lựa chọn đã xem xét (Options considered):**
  - **Claim transformation trong `OnTokenValidated` (chế độ Keycloak), parse `realm_access`/`resource_access`, lọc theo `RbacRoles.All`, thêm claim `ClaimTypes.Role` (Chọn):** *Chọn vì:* ánh xạ **tường minh** nằm trong code API/`IdentityAccess` (dễ test đơn vị), RBAC hiện có (`IsInRole`/policy/handler) **không đổi**, không phụ thuộc cấu hình phía Keycloak; chỉ áp cho chế độ Keycloak (HS256 nội bộ giữ nguyên hành vi).
  - **Keycloak protocol mapper phát claim `roles` phẳng + đặt `RoleClaimType`:** *Loại vì:* đẩy logic ánh xạ sang cấu hình realm (kém tường minh/khó test ở phía ứng dụng), ràng buộc realm JSON; vẫn cần lọc role mặc định của Keycloak.
  - **`IClaimsTransformation` service:** *Loại (hiện tại) vì:* chạy mỗi lần truy cập principal, cần cẩn thận idempotency; đặt trong `OnTokenValidated` một lần/token là đủ và khu trú ở nhánh Keycloak.
- **Quyết định (Decision):** Thêm `IdentityAccess.Infrastructure.Security.KeycloakRoleClaimsMapper` (pure logic): `ExtractBusinessRoles(ClaimsPrincipal)` đọc `realm_access.roles` + mọi `resource_access.<client>.roles`, **chỉ** chấp nhận tên khớp đúng `RbacRoles.All` (bỏ qua role mặc định Keycloak như `offline_access`/`uma_authorization`/roles client `account`), JSON lỗi → bỏ qua (fail-safe, không cấp quyền); `ApplyRoleClaims(ClaimsIdentity)` thêm claim `identity.RoleClaimType` (mặc định `ClaimTypes.Role`), không trùng. `JwtBearerAuthenticationExtensions.ConfigureKeycloak` gắn `events.OnTokenValidated` gọi `ApplyRoleClaims`. Ánh xạ là **đồng nhất tên** (roles Keycloak đặt trùng tên vai trò nghiệp vụ từ ST-P14-02), lọc theo tập hợp lệ.
- **Lý do (Rationale):** Đạt FR-24 mà không đụng RBAC/endpoint hiện có; ánh xạ tường minh, test được ở tầng unit; khu trú ở nhánh Keycloak nên HS256 nội bộ (chuyển tiếp) không bị ảnh hưởng. `KeycloakRoleClaimsMapper` là khái niệm kỹ thuật, không phát sinh thuật ngữ nghiệp vụ mới (các vai trò đã có trong `docs/domain-glossary.md`).
- **Đánh đổi/Hệ quả (Trade-off):** Phụ thuộc cấu trúc claim đặc thù Keycloak (`realm_access`/`resource_access`) — nếu Keycloak đổi layout claim cần cập nhật mapper. Chỉ nhận đúng 3 vai trò nghiệp vụ; role khác (kể cả role nghiệp vụ tương lai) phải bổ sung `RbacRoles`. Test với Keycloak thật (Testcontainers) thuộc ST-P14-09; story này dùng token RS256 tự chứa.
- **Xác minh:** Unit (`KeycloakRoleClaimsMapperTests`, 8 ca: realm roles, client roles, lọc role lạ, gộp không trùng, JSON lỗi, không có role, `ApplyRoleClaims`→`IsInRole`, không nhân đôi) + integration (`KeycloakRbacRoleMappingIntegrationTests`, 5 ca: realm role `SystemAdministrator`→200; chỉ `BusinessOperator`→403 ở endpoint admin; client role `IntegrationClient`→200 ở `NotificationRead`; chỉ role mặc định Keycloak→403; `IntegrationClient`→403 ở endpoint admin). **3 tầng pass: Unit 225, Integration 112, E2E 36.**
- **Trạng thái (Status):** Active

### DEC-014 — AdminUI đăng nhập OIDC bằng thư viện `angular-auth-oidc-client` (thay form credential nội bộ)
- **Ngày:** 2026-12-04
- **Bối cảnh (Context):** ST-P14-05 cần `AdminUI` (Angular 17.3 SPA) đăng nhập qua `Keycloak` bằng OIDC Authorization Code + PKCE (redirect, callback, lưu/refresh token, `Đăng xuất` end-session), thay form đăng nhập credential nội bộ `POST /api/auth/login` (DEC-010, FR-21; `docs/ux.md` mục 3.1). Client `admin-ui` là public + PKCE (ST-P14-02). Đại ca chọn: (1) dùng thư viện OIDC, (2) gỡ luôn màn Đăng nhập credential + Quên/Đặt lại mật khẩu khỏi AdminUI.
- **Các lựa chọn đã xem xét (Options considered):**
  - **Thư viện `angular-auth-oidc-client@17.1.0` (Đại ca chọn):** thư viện chuẩn, bảo trì tốt, hợp Angular 17; xử lý PKCE (code_verifier/challenge), validate id/access token, silent renew + refresh token, end-session, `authInterceptor` gắn token theo `secureRoutes`. *Chọn vì:* giảm code bảo mật tự viết dễ sai, đúng chuẩn, nhanh và an toàn hơn.
  - **Tự viết PKCE thủ công:** *Loại vì:* khối lượng lớn code bảo mật nhạy cảm (sinh verifier/challenge, đổi token, lưu/refresh, nonce/state, end-session), rủi ro cao, không tạo giá trị so với thư viện đã kiểm chứng.
- **Quyết định (Decision):** Thêm dependency `angular-auth-oidc-client@17.1.0`; cấu hình `provideAuth` (authority realm Keycloak, client `admin-ui`, `responseType=code`, `useRefreshToken`/`silentRenew`, `scope=openid profile email`, `secureRoutes=['/api']`) đọc từ `src/environments/environment.ts`. `AuthService` thành facade bọc `OidcSecurityService` (`initialize()` qua `APP_INITIALIZER` để xử lý callback; `login()=authorize()`; `logout()=logoff()` end-session; vai trò từ payload access token qua `extractBusinessRoles`, phản chiếu DEC-013 phía API). Guards chuyển sang `isAuthenticated$` (async); interceptor: `authInterceptor()` của thư viện gắn token + `apiErrorInterceptor` xử lý 401 từ `/api` bằng cách **làm mới token một lần rồi gọi lại request** (không tự `authorize()` redirect — tránh vòng lặp redirect vô hạn khi token hợp lệ vẫn bị API từ chối; trường hợp chưa đăng nhập do route guard xử lý). **Gỡ** `LoginComponent` form credential (đổi thành màn Loading/Error redirect), gỡ màn `ForgotPassword`/`ResetPassword` + route + `auth.models.ts` (credential/reset nội bộ do Keycloak đảm nhiệm).
- **Lý do (Rationale):** Đạt FR-21 và đúng `docs/ux.md` mục 3.1 (redirect OIDC, không form, trạng thái Loading/Error/Success, `Đăng xuất` end-session); không tự xây luồng bảo mật; bám NFR-05 (xác thực qua Keycloak). Giữ `RBAC` điều hướng AdminUI nhất quán backend (lọc đúng 3 vai trò nghiệp vụ).
- **Đánh đổi/Hệ quả (Trade-off):** Thêm 1 dependency runtime (bundle lớn hơn) và phụ thuộc API thư viện. Endpoint `/api/auth/*` nội bộ (login/password-reset) **chưa** gỡ ở backend (thuộc ST-P14-08); AdminUI không còn gọi chúng. Cấu hình OIDC hiện ở `environment.ts` giá trị dev (Keycloak host 8180, redirect `http://localhost:4200`); non-local cần override qua `environment.<config>.ts` + fileReplacements khi deploy (ST-P14 deploy). Đăng nhập OIDC với Keycloak thật (e2e trình duyệt) thuộc ST-P14-09; story này phủ bằng unit/component test (TestBed) — AdminUI chưa có harness e2e trình duyệt.
- **Xác minh:** `ng build` pass; unit/component test (Karma/ChromeHeadless) **63 pass** gồm mới: `keycloak-roles.spec` (ánh xạ role), `auth.service.spec` (initialize/login/logout/role), `auth.guards.spec` (authGuard/guestGuard/systemAdminGuard), `login.component.spec` (redirect/error/retry), `api-error.interceptor.spec` (làm mới+gọi lại 401, không lặp redirect). Backend không đổi (3 tầng .NET vẫn Unit 225/Integration 112/E2E 36 từ ST-P14-04). Fix hậu-tích-hợp (2026-12-04): bỏ `offline_access` khỏi `scope` (Keycloak từ chối offline token cho SPA → 400 `not_allowed`); đổi `apiErrorInterceptor` từ auto-`authorize()` sang làm mới+gọi lại (sửa vòng lặp redirect khi API trả 401 cho token hợp lệ).
- **Trạng thái (Status):** Active

### DEC-015 — Bật Keycloak-mode cho API chạy cục bộ (dev) qua `appsettings.Development.json`
- **Ngày:** 2026-12-04
- **Bối cảnh (Context):** Sau ST-P14-05, AdminUI đăng nhập OIDC lấy access token Keycloak (RS256, `iss=http://localhost:8180/realms/notification-system`, `aud=notification-system-api`). Khi chạy API cục bộ ngoài container (`dotnet run`, profile `http` → `http://localhost:5000`, `ASPNETCORE_ENVIRONMENT=Development`) — là cách `deploy.md` cho phép để debug — API chỉ đọc `appsettings.json` (không có mục `Keycloak`) nên rơi về chế độ JWT nội bộ HS256 (DEC-012) và **từ chối** token RS256 của Keycloak (401). Cấu hình `Keycloak__*` hiện chỉ tồn tại ở env của `docker-compose` (cho container `api`), không áp dụng cho tiến trình `dotnet run` cục bộ (dotnet không tự đọc `.env`).
- **Các lựa chọn đã xem xét (Options considered):**
  - **`appsettings.Development.json` cho Api (Đại ca chọn):** thêm mục `Keycloak` (Authority `http://localhost:8180/...`, Audience `notification-system-api`, `RequireHttpsMetadata=false`) chỉ nạp khi môi trường Development. *Chọn vì:* không cần thao tác thủ công mỗi máy, "chạy là nhận token Keycloak"; giá trị không phải secret nên commit được (đúng `deploy.md`).
  - **`dotnet user-secrets` / biến môi trường shell:** *Loại vì:* mỗi lập trình viên phải tự set, dễ quên → tái diễn lỗi 401; không chia sẻ được qua repo.
  - **Chạy API chỉ trong Docker + trỏ proxy AdminUI sang :8080:** *Loại vì:* token `iss=localhost:8180` lệch authority container `keycloak:8080` → vẫn 401 trừ khi chỉnh `KC_HOSTNAME`; mất khả năng debug API ngoài container.
- **Quyết định (Decision):** Thêm `src/Hosts/Api/appsettings.Development.json` với mục `Keycloak` trỏ authority/issuer `http://localhost:8180/realms/notification-system` (đúng issuer mà trình duyệt dùng), `Audience=notification-system-api`, `RequireHttpsMetadata=false`. Giữ nguyên env `Keycloak__Authority=http://keycloak:8080/...` ở `docker-compose`: theo thứ tự ưu tiên cấu hình ASP.NET Core (env > appsettings.{Env}.json), container vẫn dùng authority nội bộ, không bị file này ghi đè.
- **Lý do (Rationale):** Khớp issuer/audience thực của token (đã kiểm chứng), JWKS tại `localhost:8180` truy cập được; dùng lại nguyên logic validate Keycloak (RS256/JWKS) của ST-P14-03; chỉ là cấu hình dev, không secret, không đổi code.
- **Đánh đổi/Hệ quả (Trade-off):** Thêm một nguồn cấu hình dev (file Development) song song với env compose; phải giữ hai nơi đồng bộ về realm/audience. Chỉ có hiệu lực khi `ASPNETCORE_ENVIRONMENT=Development` (đúng profile `http` của Api). Non-local vẫn cấu hình qua env/secret theo `deploy.md`.
- **Xác minh:** API khởi động sạch với file mới (chạy thử `ASPNETCORE_ENVIRONMENT=Development` trên cổng phụ 5099, bind/serve OK, không lỗi cấu hình). Kiểm chứng token Keycloak được chấp nhận end-to-end cần khởi động lại tiến trình API cục bộ (:5000) để nạp file, rồi tải lại dashboard — xác nhận gọi `/api` trả dữ liệu thay vì 401.
- **Trạng thái (Status):** Active

### DEC-016 — Gỡ màn quản lý `UserAccount`/`IntegrationClientCredential` khỏi `AdminUI` (quản lý tại Keycloak)
- **Ngày:** 2026-12-04
- **Bối cảnh (Context):** Sau khi `AdminUI` đăng nhập qua Keycloak (ST-P14-05) và vai trò nghiệp vụ lấy từ Keycloak roles (ST-P14-04, DEC-013), màn `Tài khoản người dùng` của `AdminUI` (route `/user-accounts`, gồm dialog `Thông tin xác thực IntegrationClient`) làm CRUD `UserAccount` + credential nội bộ qua `/api/admin/users` — đúng chức năng **FR-17/FR-18 đã Superseded** bởi FR-24/FR-22 (DEC-010). Theo `architecture.md` §8.1/§8.5 (đã chốt), quản lý người dùng/vai trò và client/secret `IntegrationClient` **do Keycloak đảm nhiệm**. Màn này còn gây hiểu nhầm: tạo `UserAccount` ở đây không tạo user Keycloak nên không đăng nhập được. Đại ca yêu cầu gỡ ngay.
- **Các lựa chọn đã xem xét (Options considered):**
  - **Gỡ màn khỏi `AdminUI` (Đại ca chọn):** quản lý user/vai trò & IntegrationClient tại **Keycloak Admin Console**. *Chọn vì:* đúng hướng đã chốt (§8.5, FR-24/FR-22), bỏ UX lạc hậu/gây hiểu nhầm, không trùng lặp Keycloak console; song song cách ST-P14-05 đã gỡ form login.
  - **Giữ màn, đọc read-only từ Keycloak Admin API:** *Loại vì:* không thuộc FR/DEC nào; cần cấp cho `AdminUI`/API quyền realm-management + endpoint mới (dựng lại một phần Keycloak console); muốn làm phải mở FR/DEC + story riêng.
  - **Giữ nguyên CRUD nội bộ:** *Loại vì:* thao tác trên `UserAccount` nội bộ không còn là nguồn xác thực → vô nghĩa và gây hiểu nhầm.
- **Quyết định (Decision):** Gỡ khỏi `AdminUI`: route `/user-accounts`, mục nav, `features/user-accounts/*` (component + `user-account-dialog` + `user-credentials-dialog` + spec), `core/user-accounts/*` (service + models). Giữ `systemAdminGuard` (các màn khác còn dùng) và màn `Hồ sơ người nhận EndUser`. Backend `/api/admin/users` **chưa** gỡ ở story này — thuộc ST-P14-08 (gỡ cơ chế nội bộ); `AdminUI` không còn gọi tới.
- **Lý do (Rationale):** Bám FR-24 (quản lý user/vai trò do Keycloak), FR-22/ST-P14-06 (client credentials IntegrationClient tại Keycloak) và `architecture.md` §8.5; giảm bề mặt UI nội bộ không còn hiệu lực.
- **Đánh đổi/Hệ quả (Trade-off):** Cung cấp/khóa user & cấp/rotate secret IntegrationClient giờ là thao tác trong **Keycloak Admin Console** (quyền realm-management), khác với trước (làm trong `AdminUI`). Backend endpoint `/api/admin/users` còn tồn tại tới ST-P14-08 (không có UI gọi). Nếu sau này cần "danh bạ user" đọc trong `AdminUI` → mở FR/DEC + story mới.
- **Xác minh:** `ng build` pass; unit/component test (Karma/ChromeHeadless) pass sau khi gỡ spec `user-accounts` và cập nhật `main-layout.component.spec` (dùng `Mẫu thông báo` làm mục admin kiểm tra ẩn). `ux.md` cập nhật (sitemap, bảng mapping, §3.10).
- **Trạng thái (Status):** Active

### DEC-017 — `IntegrationClient` lấy `JwtBearer` trực tiếp từ Keycloak (client credentials), API không phát token
- **Ngày:** 2026-12-04
- **Bối cảnh (Context):** ST-P14-06 (FR-22) yêu cầu `IntegrationClient` lấy `JwtBearer` qua OAuth2 client credentials (`Service Account`) của Keycloak. Hạ tầng đã sẵn sàng từ các story trước: client `integration-client` (confidential + service account, realm role `IntegrationClient`, audience mapper `notification-system-api`) có trong realm (ST-P14-02, DEC-011); API validate token Keycloak RS256/JWKS đúng issuer/audience (ST-P14-03, DEC-012); ánh xạ `realm_access.roles`/`resource_access.<client>.roles` → `RBAC` qua `KeycloakRoleClaimsMapper` (ST-P14-04, DEC-013); endpoint `POST /api/notifications` đã gắn `RequireAuthorization(RbacPolicies.IntegrationClient)`. Câu hỏi của story: luồng này cần code mới gì, và cơ chế cấp token client credentials **nội bộ** (`IssueClientCredentialsTokenUseCase` + endpoint nội bộ) đi về đâu.
- **Các lựa chọn đã xem xét (Options considered):**
  - **Client tự lấy token trực tiếp từ Keycloak token endpoint; API chỉ validate (chọn):** `IntegrationClient` gọi `{authority}/protocol/openid-connect/token` (`grant_type=client_credentials`, `client_id=integration-client`, `client_secret`) → nhận access token RS256 có role `IntegrationClient`, rồi gọi API với `Authorization: Bearer`. *Chọn vì:* đúng chuẩn OAuth2/OIDC và đúng hướng DEC-010 (Keycloak là nguồn xác thực/cấp token duy nhất); hạ tầng đã đủ nên **không cần code sản phẩm mới** — chỉ cần xác minh end-to-end + tài liệu hoá; secret/rotate do Keycloak quản lý.
  - **API proxy/tự phát token client credentials (giữ cơ chế nội bộ):** *Loại vì:* trùng vai trò với Keycloak, đi ngược DEC-010; endpoint cấp token nội bộ đã thuộc diện Superseded.
- **Quyết định (Decision):** `IntegrationClient` lấy `JwtBearer` **trực tiếp từ Keycloak** bằng client credentials; API **không** phát/không proxy token, chỉ validate RS256/JWKS + ánh xạ role → RBAC (đã có). ST-P14-06 **không thêm code sản phẩm**; phạm vi story = (a) xác minh luồng bằng 3 tầng test tự chứa, (b) tài liệu hoá luồng vận hành (`deploy.md §2.1`). Cơ chế cấp token client credentials **nội bộ** (`IssueClientCredentialsTokenUseCase` + endpoint nội bộ) được xác nhận Superseded; việc gỡ code thuộc **ST-P14-08** (cùng các cơ chế auth nội bộ khác), không gỡ trong story này để tránh mở rộng phạm vi.
- **Lý do (Rationale):** Đạt FR-22 đúng chuẩn với bề mặt thay đổi tối thiểu; tái dùng toàn bộ logic validate/map role đã kiểm chứng (ST-P14-03/04); tránh trùng lặp chức năng với Keycloak; giữ ranh giới story (gỡ cơ chế nội bộ gom về ST-P14-08).
- **Đánh đổi/Hệ quả (Trade-off):** Test tự chứa tiêm JWKS tĩnh (khóa RSA) thay vì gọi Keycloak thật — kiểm chứng ánh xạ role + policy + chữ ký/issuer/audience ở mức contract, **không** kiểm chứng việc Keycloak thực sự phát token cho service account; phần đó (Testcontainers Keycloak thật) thuộc **ST-P14-09**. Cấu hình test chạy môi trường `Development`/`Testing` phải chủ động ép đúng chế độ auth (ví dụ `RbacAuthorizationIntegrationTests` set `Keycloak:Authority=""` để giữ HS256) vì `appsettings.Development.json` (DEC-015) bị copy vào output test có thể lẫn vào content root và lật sang Keycloak-mode.
- **Xác minh:** Unit `KeycloakRoleClaimsMapperTests` (+1 ca: token service account `realm_access=[IntegrationClient,offline_access,uma_authorization]` → chỉ map `IntegrationClient`). Integration `KeycloakClientCredentialsIntegrationTests` (3 ca: token service account role `IntegrationClient` → 200 ở endpoint policy `IntegrationClient`; `BusinessOperator` → 403; không token → 401; tự chứa RSA/JWKS tĩnh). E2E `KeycloakClientCredentialsE2ETests` (2 ca: token client credentials `IntegrationClient` → `POST /api/notifications` 201 Created; `SystemAdministrator` → 403; Testcontainers Postgres, API chế độ Keycloak). **3 tầng pass: Unit 226, Integration 115, E2E 38.**
- **Trạng thái (Status):** Active

### DEC-018 — `EndUser` xác thực qua Keycloak; liên kết `EndUserProfile` với Định danh chủ thể Keycloak (`sub`) bằng trường riêng
- **Ngày:** 2026-12-04
- **Bối cảnh (Context):** ST-P14-07 (FR-25) yêu cầu `EndUser` xác thực qua Keycloak để truy xuất `InAppNotification` của mình; định danh `EndUser` liên kết với subject (`sub`) của Keycloak, giữ `EndUserProfile` (DEC-005) làm dữ liệu nghiệp vụ. `architecture.md §8.5` đã chốt "bổ sung liên kết giữa `EndUserProfile` (khóa định danh hệ thống nguồn) và `sub`; **quy ước đồng bộ/khớp định danh chốt khi thiết kế chi tiết ST-P14-07**". Hiện trạng: endpoint pull in-app (`/api/in-app-notifications*`) đã có từ FR-12 nhưng lấy `sub`/`NameIdentifier` **trực tiếp** làm `RecipientUserId` lọc; trong khi `InAppNotification.RecipientUserId` được lưu theo **định danh hệ thống nguồn** (`EndUserProfile.ExternalUserId`) khi dispatch. ⇒ cần quy ước khớp `sub` ↔ người nhận.
- **Các lựa chọn đã xem xét (Options considered):**
  - **Thêm trường liên kết `KeycloakSubject` (`sub`) trên `EndUserProfile` (Đại ca chọn):** pull in-app phân giải token `sub` → `EndUserProfile(KeycloakSubject=sub)` → `ExternalUserId` → lọc `InAppNotification` theo `ExternalUserId`. *Chọn vì:* bảo toàn DEC-005 (giữ `ExternalUserId` làm khóa người nhận, không đổi cách dispatch lưu in-app); đúng chữ §8.5 ("bổ sung liên kết"); mapping là dữ liệu quản trị trong hệ thống, không đẩy vào cấu hình Keycloak.
  - **Khớp qua claim mang `ExternalUserId` trong token:** *Loại vì:* đẩy mapping sang user attribute/claim mapper của Keycloak (mọi EndUser phải có attribute đúng), khó kiểm soát nhất quán phía hệ thống.
  - **Dùng chính `sub` làm `ExternalUserId` cho in-app:** *Loại vì:* lệch DEC-005 (khóa theo định danh hệ thống nguồn) trừ khi nguồn cấp `sub`.
- **Quyết định (Decision):**
  - **Mô hình:** thêm trường `KeycloakSubject` (claim `sub`, nullable, unique khi khác null) trên `EndUserProfile` (glossary: *Định danh chủ thể Keycloak* / `KeycloakSubject`). Thiết lập liên kết qua đường quản trị `EndUserProfile` hiện có (`POST`/`PUT /api/admin/end-user-profiles`, policy `SystemAdministrator`): bổ sung `keycloakSubject` tùy chọn + kiểm tra trùng.
  - **Phân giải khi pull:** giữ 4 use case in-app nhận `RecipientUserId` (= `ExternalUserId`) **không đổi** (test unit use case không ảnh hưởng). Thêm `InAppRecipientResolver` (Delivery.Application) phân giải `sub` → `ExternalUserId` qua cổng cross-module `IEndUserProfileReferenceProvider.GetByKeycloakSubjectAsync` (mở rộng cổng sẵn có trong `SharedKernel`). Endpoint gọi resolver trước, map lỗi sang HTTP: thiếu `sub` → 401; `sub` chưa liên kết hồ sơ → 403; **hồ sơ `Locked` → 403** (Đại ca chọn chặn pull khi bị khóa); hợp lệ → lọc in-app theo `ExternalUserId`.
  - **RBAC:** in-app pull vẫn `RequireAuthorization()` (chỉ cần đã xác thực) + kiểm soát ownership qua resolver; **không** thêm vai trò nghiệp vụ `EndUser` (ngoài 3 vai trò chuẩn), đúng §8.1 ("client cho EndUser tùy thiết kế").
  - **Không đổi** cách dispatch lưu `InAppNotification` (vẫn theo `Recipient` = định danh nguồn).
- **Lý do (Rationale):** Đạt FR-25 với bề mặt tối thiểu và bảo toàn DEC-005; giữ ranh giới module (Delivery không phụ thuộc `IdentityAccess` trực tiếp, chỉ qua cổng `SharedKernel`); logic nghiệp vụ (khóa/không liên kết → từ chối) nằm ở Application (resolver), endpoint chỉ điều phối + map HTTP (đúng `conventions.md` mục 7).
- **Đánh đổi/Hệ quả (Trade-off):** Hành vi pull in-app **thay đổi**: trước đây mọi principal đã xác thực lọc theo `sub` trực tiếp; nay bắt buộc `sub` khớp một `EndUserProfile` Active đã liên kết (nếu chưa liên kết → 403). Test integration/e2e in-app phải seed hồ sơ liên kết (đã cập nhật). Việc gán `KeycloakSubject` là thao tác quản trị/đồng bộ (chưa tự động hoá JIT-link theo claim — nếu cần sẽ mở story riêng). Resolver chặn theo chuỗi `Status == "Active"` (hợp đồng `EndUserProfileReference.Status`); trạng thái mới trong tương lai mặc định bị chặn (an toàn).
- **Xác minh:** Unit (+9): `EndUserProfileTests` (Link `sub` hợp lệ/rỗng), `EndUserProfileUseCaseTests` (create/update link `sub`, trùng `sub` → Conflict), `InAppRecipientResolverTests` (Active→Ok/ExternalUserId; thiếu sub→401; chưa liên kết→403; Locked→403). Integration `InAppNotificationsApiIntegrationTests` (seed hồ sơ liên kết; chỉ trả in-app của chính mình; by-id của người khác→404; `sub` chưa liên kết→403; hồ sơ Locked→403). E2E `EndUserInAppKeycloakE2ETests` (API chế độ Keycloak RS256/JWKS tĩnh: token EndUser `sub` đã liên kết → pull đúng in-app của mình; hồ sơ Locked→403) + cập nhật `InAppNotificationsE2ETests` (seed hồ sơ liên kết). Migration `AddEndUserProfileKeycloakSubject` (cột nullable + unique filtered index, reversible). **3 tầng pass: Unit 235, Integration 117, E2E 40.** *(Ghi chú: `IntegrationEventReceiveE2ETests` là test flaky sẵn có do đua thời gian publish/consume RabbitMQ — không liên quan ST-P14-07; pass khi chạy lại và trong lần chạy đủ bộ.)* Test với Keycloak thật/Testcontainers (đăng nhập EndUser qua Keycloak, client EndUser trong realm) thuộc **ST-P14-09**.
- **Trạng thái (Status):** Active

### DEC-019 — Gỡ cơ chế auth nội bộ (ST-P14-08); giữ nhánh validate HS256 chuyển tiếp tới ST-P14-09
- **Ngày:** 2026-12-07
- **Bối cảnh (Context):** ST-P14-08 (DEC-010) thực thi **gỡ** các cơ chế xác thực nội bộ đã bị Keycloak thay thế: đăng nhập credential (`/api/auth/login`), endpoint client credentials nội bộ (`/api/auth/client-credentials/token`), tự đặt lại mật khẩu (`/api/auth/password-reset/*`), phát `JWT` HS256 (`JwtTokenIssuer`), quản lý tài khoản nội bộ (`/api/admin/users`, `UserAccount`/`IntegrationClientCredential`/`PasswordResetToken`). Vướng mắc (CLAUDE.md §8/§10): ~35 test integration/e2e của các endpoint **còn giữ lại** (Notification/Delivery/Administration/Template…) đang tự ký token **HS256** và dựa vào **nhánh VALIDATE HS256** (`ConfigureInternalHs256`, dual-mode DEC-012) để xác thực. Gỡ nhánh validate này sẽ phá DoD 3 tầng của chính story.
- **Các lựa chọn đã xem xét (Options considered):**
  - **Hẹp — gỡ features/surface/issuer + drop bảng, GIỮ nhánh validate HS256 (Đại ca chọn):** ~35 test còn lại vẫn xanh; đại tu test sang Keycloak-mode + gỡ nhánh validate HS256 để lại cho **ST-P14-09**. *Chọn vì:* bám đúng lộ trình `architecture.md §8.5`/DEC-012 ("gỡ cơ chế nội bộ → đại tu test sau"), giữ DoD 3 tầng pass, không phình scope (§10).
  - **Rộng — gỡ luôn nhánh validate HS256 (API chỉ còn Keycloak RS256):** *Loại vì:* buộc di trú ~35 test sang RS256/JWKS tĩnh ngay trong story (kéo phần đại tu test của ST-P14-09 về đây), lớn hơn/rủi ro hơn, làm mờ ranh giới 08/09.
- **Quyết định (Decision):** Gỡ toàn bộ code cơ chế nội bộ trong module `IdentityAccess` (Presentation `/api/auth/*` + `/api/admin/users`; Application `UserAccounts`/`IntegrationClientCredentials`/`Authentication`/`PasswordReset` + các port `Abstractions`; Domain `UserAccount`/`IntegrationClientCredential`/`PasswordResetToken`; Infrastructure `JwtTokenIssuer`/`Pbkdf2CredentialHasher`/`Email` + 3 repository + 3 EF configuration; bỏ `SeedDevelopmentData`). Migration `RemoveInternalAuthTables` drop 3 bảng (`UserAccounts`/`IntegrationClientCredentials`/`PasswordResetTokens`, reversible — `Down` tái tạo cấu trúc + index). **Giữ** nhánh `ConfigureInternalHs256` (validate) + `JwtOptions` cho giai đoạn chuyển tiếp/test. Dọn policy rate-limit `"auth-strict"` (đã chết vì chỉ phục vụ `/api/auth/*`) và test `RateLimitingApiIntegrationTests` (nhắm endpoint đã gỡ). Cập nhật `OpenApiDocumentE2ETests` (mẫu operation ẩn danh đổi từ `/api/auth/login` sang `/`). **Di trú dữ liệu:** không giữ bảng user nội bộ — `AuditLog.ActorUserId` đã lưu actor (`sub`/username) dạng chuỗi từ claim token, **không FK** tới `UserAccount`, nên truy vết audit vẫn đủ; không di trú hash mật khẩu/secret (cấp lại ở Keycloak, §8.5).
- **Lý do (Rationale):** Hoàn tất FR-21→FR-25/DEC-010 (gỡ bề mặt nội bộ bị thay thế); bám lộ trình `architecture.md §8.4/§8.5` và DEC-012; giữ nguyên `EndUserProfile` (DEC-005), RBAC và ánh xạ Keycloak (DEC-013). Các tên nghiệp vụ gỡ đi được chú thích "ngừng dùng" trong `docs/domain-glossary.md` (không xoá — giữ truy vết, §5).
- **Đánh đổi/Hệ quả (Trade-off):** (1) Nhánh **validate** HS256 vẫn còn (chỉ test/môi trường chưa cấu hình Keycloak dùng) tới khi ST-P14-09 đại tu test sang Keycloak-mode rồi gỡ. (2) Mất test integration cho rate-limit (chỉ còn phủ ở mức cấu hình; `"ingest"` không có test riêng — ghi Deferred). (3) Drop bảng là phá huỷ dữ liệu (chốt §8.5), `Down` chỉ tái tạo cấu trúc không phục hồi dữ liệu. **Supersedes** phần code của DEC-001/002/003/004/006 (vốn đã Superseded ở DEC-010 — nay gỡ code).
- **Xác minh:** `dotnet build` 0 error. **3 tầng pass: Unit 207, Integration 106, E2E 35** *(ca `IntegrationEventReceiveE2ETests` là flaky RabbitMQ sẵn có — không liên quan ST-P14-08, không đụng outbox/worker; pass khi chạy cô lập 896ms và trong lần chạy đủ bộ khác)*. Đại tu test auth sang Keycloak-mode + gỡ nhánh validate HS256 + Testcontainers Keycloak thuộc **ST-P14-09**.
- **Trạng thái (Status):** Active

### DEC-020 — Worker (generic host) đăng ký `EndpointDataSource` rỗng để dựng được `AuthorizationPolicyCache`
- **Ngày:** 2026-12-07
- **Bối cảnh (Context):** Khi chạy host `Worker` (generic host qua `Host.CreateApplicationBuilder`; ở `Development` bật `ValidateOnBuild`), DI ném lỗi *"Unable to resolve service for type `Microsoft.AspNetCore.Routing.EndpointDataSource` while attempting to activate `Microsoft.AspNetCore.Authorization.Policy.AuthorizationPolicyCache`"*. Nguyên nhân: module `IdentityAccess` đăng ký `AddAuthorization()` (dùng chung cho `Api`) kéo theo `AuthorizationPolicyCache` (singleton) **phụ thuộc `EndpointDataSource`** — chỉ tồn tại ở web host có routing; `Worker` không phục vụ HTTP nên không có. **Lỗi có sẵn, KHÔNG do ST-P14-08** (`RbacAuthorizationExtensions`/`JwtBearerAuthenticationExtensions` đăng ký auth không đổi — đã kiểm git diff), phát hiện khi Đại ca chạy `Worker.Outbox`.
- **Các lựa chọn đã xem xét (Options considered):**
  - **Đăng ký một `EndpointDataSource` rỗng trong `Worker/Program.cs` (chọn):** `AddSingleton<EndpointDataSource>(new DefaultEndpointDataSource([]))`. *Chọn vì:* localized ở host `Worker`, không đụng module dùng chung/`Api`; dịch vụ **trơ** vì `Worker` không chạy middleware authorization; rủi ro thấp nhất.
  - **Tách auth khỏi `ConfigureServices` của module để host không-web không đăng ký:** *Loại (hiện tại) vì:* đúng kiến trúc hơn nhưng đụng module dùng chung + `Api`, rủi ro cao cho một bugfix host; để lại follow-up nếu cần dọn.
  - **Tắt `ValidateOnBuild` ở `Worker`:** *Loại vì:* che lỗi thay vì sửa, mất lợi ích validate DI khi khởi động.
- **Quyết định (Decision):** Thêm `builder.Services.AddSingleton<EndpointDataSource>(new DefaultEndpointDataSource(Array.Empty<Endpoint>()))` (kèm comment giải thích) trong **cả hai** generic host: `src/Hosts/Worker/Program.cs` (consumer `NotificationWorker`) và `src/Hosts/Worker.Outbox/Program.cs` (outbox publisher). Host `Api` là web host nên không cần.
- **Lý do (Rationale):** Khôi phục khả năng khởi động cả hai worker host với thay đổi tối thiểu, không ảnh hưởng `Api`/module/test; phù hợp bản chất worker (không dùng authorization).
- **Đánh đổi/Hệ quả (Trade-off):** Các worker host vẫn đăng ký authentication/authorization (thừa nhưng vô hại). Muốn sạch hơn (host không-web không đăng ký auth) cần refactor module → follow-up, ngoài phạm vi.
- **Xác minh:** Cả `Worker` và `Worker.Outbox` qua `Build()` (DI validation) OK — chỉ dừng ở bước kết nối Postgres với connection string giả (kỳ vọng). `dotnet build` solution 0 error; 3 tầng test không đổi (thay đổi chỉ ở 2 host worker, không đụng `Api`/module/test).
- **Trạng thái (Status):** Active
