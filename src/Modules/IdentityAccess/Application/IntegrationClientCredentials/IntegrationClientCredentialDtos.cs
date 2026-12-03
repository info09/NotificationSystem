namespace IdentityAccess.Application.IntegrationClientCredentials;

/// <summary>
/// DTO thông tin Thông tin xác thực IntegrationClient.
/// </summary>
/// <param name="Id">Mã định danh credential.</param>
/// <param name="UserAccountId">Mã định danh tài khoản.</param>
/// <param name="ClientId">ClientId.</param>
/// <param name="Status">Trạng thái.</param>
/// <param name="CreatedAtUtc">Thời điểm tạo.</param>
/// <param name="ExpiresAtUtc">Thời điểm hết hạn.</param>
/// <param name="RevokedAtUtc">Thời điểm vô hiệu hóa.</param>
/// <param name="LastRotatedAtUtc">Thời điểm xoay secret gần nhất.</param>
public sealed record IntegrationClientCredentialDto(
    Guid Id,
    Guid UserAccountId,
    string ClientId,
    string Status,
    DateTime CreatedAtUtc,
    DateTime? ExpiresAtUtc,
    DateTime? RevokedAtUtc,
    DateTime? LastRotatedAtUtc);

/// <summary>
/// Yêu cầu tạo Thông tin xác thực IntegrationClient.
/// </summary>
/// <param name="ClientId">ClientId tùy chọn.</param>
/// <param name="ExpiresAtUtc">Thời điểm hết hạn.</param>
public sealed record CreateIntegrationClientCredentialAppRequest(
    string? ClientId,
    DateTime? ExpiresAtUtc);

/// <summary>
/// Kết quả tạo Thông tin xác thực IntegrationClient có chứa secret plaintext một lần.
/// </summary>
/// <param name="Credential">Thông tin credential.</param>
/// <param name="ClientSecret">Client secret plaintext chỉ trả về một lần.</param>
public sealed record CreatedIntegrationClientCredentialResponse(
    IntegrationClientCredentialDto Credential,
    string ClientSecret);

/// <summary>
/// Kết quả xoay secret Thông tin xác thực IntegrationClient.
/// </summary>
/// <param name="Credential">Thông tin credential.</param>
/// <param name="ClientSecret">Client secret plaintext mới.</param>
public sealed record RotatedIntegrationClientCredentialResponse(
    IntegrationClientCredentialDto Credential,
    string ClientSecret);
