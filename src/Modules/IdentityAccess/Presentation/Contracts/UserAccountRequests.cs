namespace IdentityAccess.Presentation;

/// <summary>
/// Yêu cầu tạo Tài khoản người dùng.
/// </summary>
/// <param name="UserName">Tên đăng nhập.</param>
/// <param name="Email">Email.</param>
/// <param name="DisplayName">Tên hiển thị.</param>
/// <param name="Role">Vai trò.</param>
/// <param name="Password">Mật khẩu plaintext.</param>
public sealed record CreateUserAccountRequest(
    string? UserName,
    string? Email,
    string? DisplayName,
    string? Role,
    string? Password);

/// <summary>
/// Yêu cầu cập nhật Tài khoản người dùng.
/// </summary>
/// <param name="UserName">Tên đăng nhập.</param>
/// <param name="Email">Email.</param>
/// <param name="DisplayName">Tên hiển thị.</param>
/// <param name="Role">Vai trò.</param>
/// <param name="Password">Mật khẩu plaintext mới.</param>
public sealed record UpdateUserAccountRequest(
    string? UserName,
    string? Email,
    string? DisplayName,
    string? Role,
    string? Password);

/// <summary>
/// Yêu cầu tạo Thông tin xác thực IntegrationClient.
/// </summary>
/// <param name="ClientId">ClientId tùy chọn.</param>
/// <param name="ExpiresAtUtc">Thời điểm hết hạn.</param>
public sealed record CreateIntegrationClientCredentialRequest(
    string? ClientId,
    DateTime? ExpiresAtUtc);
