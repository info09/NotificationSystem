namespace IdentityAccess.Presentation;

/// <summary>
/// Yêu cầu cấp token bằng client credentials.
/// </summary>
/// <param name="ClientId">ClientId.</param>
/// <param name="ClientSecret">Client secret.</param>
public sealed record IssueClientCredentialsTokenRequest(
    string? ClientId,
    string? ClientSecret);

/// <summary>
/// Yêu cầu đăng nhập bằng credential nội bộ.
/// </summary>
/// <param name="UserName">Tên đăng nhập.</param>
/// <param name="Password">Mật khẩu.</param>
public sealed record LoginRequest(
    string? UserName,
    string? Password);

/// <summary>
/// Yêu cầu gửi email đặt lại mật khẩu.
/// </summary>
/// <param name="Identifier">Email hoặc tên đăng nhập.</param>
public sealed record RequestPasswordResetRequest(string? Identifier);

/// <summary>
/// Yêu cầu xác nhận đặt lại mật khẩu.
/// </summary>
/// <param name="Token">Token đặt lại mật khẩu.</param>
/// <param name="NewPassword">Mật khẩu mới.</param>
public sealed record ConfirmPasswordResetRequest(string? Token, string? NewPassword);
