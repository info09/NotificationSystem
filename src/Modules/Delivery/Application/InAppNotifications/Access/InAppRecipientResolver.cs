using BuildingBlocks.SharedKernel.Application;
using BuildingBlocks.SharedKernel.EndUserProfiles;

namespace Delivery.Application.InAppNotifications.Access;

/// <summary>
/// Phân giải Người nhận cho luồng pull Thông báo trong ứng dụng: từ Định danh chủ thể Keycloak
/// (claim <c>sub</c> của token EndUser) tra ra <c>ExternalUserId</c> của Hồ sơ người nhận EndUser đã
/// liên kết (FR-25). Chặn truy xuất khi không có hồ sơ liên kết hoặc hồ sơ bị khóa.
/// </summary>
public sealed class InAppRecipientResolver
{
    private const string ActiveStatus = "Active";

    private readonly IEndUserProfileReferenceProvider _endUserProfileReferenceProvider;

    /// <summary>
    /// Khởi tạo bộ phân giải Người nhận Thông báo trong ứng dụng.
    /// </summary>
    /// <param name="endUserProfileReferenceProvider">Cổng tham chiếu Hồ sơ người nhận EndUser.</param>
    public InAppRecipientResolver(IEndUserProfileReferenceProvider endUserProfileReferenceProvider)
    {
        _endUserProfileReferenceProvider = endUserProfileReferenceProvider;
    }

    /// <summary>
    /// Phân giải <c>ExternalUserId</c> của Người nhận từ Định danh chủ thể Keycloak.
    /// </summary>
    /// <param name="keycloakSubject">Định danh chủ thể Keycloak (claim <c>sub</c>) của EndUser.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>
    /// Kết quả chứa <c>ExternalUserId</c> khi hợp lệ; <c>Unauthorized</c> khi thiếu <c>sub</c>;
    /// <c>Forbidden</c> khi không có hồ sơ liên kết hoặc hồ sơ không ở trạng thái Active.
    /// </returns>
    public async Task<AppResult<string>> ResolveExternalUserIdAsync(
        string? keycloakSubject,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(keycloakSubject))
        {
            return AppResult<string>.Unauthorized();
        }

        var reference = await _endUserProfileReferenceProvider.GetByKeycloakSubjectAsync(
            keycloakSubject.Trim(),
            cancellationToken);

        if (reference is null)
        {
            return AppResult<string>.Forbidden();
        }

        if (!string.Equals(reference.Status, ActiveStatus, StringComparison.Ordinal))
        {
            return AppResult<string>.Forbidden();
        }

        return AppResult<string>.Ok(reference.ExternalUserId);
    }
}
