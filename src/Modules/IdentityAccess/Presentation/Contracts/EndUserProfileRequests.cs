namespace IdentityAccess.Presentation;

/// <summary>
/// Yêu cầu tạo Hồ sơ người nhận EndUser.
/// </summary>
/// <param name="ExternalUserId">Định danh hệ thống nguồn.</param>
/// <param name="DisplayName">Tên hiển thị.</param>
/// <param name="Email">Email liên hệ.</param>
/// <param name="PhoneNumber">Số điện thoại liên hệ.</param>
public sealed record CreateEndUserProfileRequest(
    string? ExternalUserId,
    string? DisplayName,
    string? Email,
    string? PhoneNumber);

/// <summary>
/// Yêu cầu cập nhật Hồ sơ người nhận EndUser.
/// </summary>
/// <param name="DisplayName">Tên hiển thị.</param>
/// <param name="Email">Email liên hệ.</param>
/// <param name="PhoneNumber">Số điện thoại liên hệ.</param>
public sealed record UpdateEndUserProfileRequest(
    string? DisplayName,
    string? Email,
    string? PhoneNumber);
