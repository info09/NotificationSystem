using IdentityAccess.Application.Abstractions;
using BuildingBlocks.SharedKernel.Application;

namespace IdentityAccess.Application.EndUserProfiles;

/// <summary>
/// Use case cập nhật Hồ sơ người nhận EndUser.
/// </summary>
public sealed class UpdateEndUserProfileUseCase
{
    private readonly IEndUserProfileRepository _endUserProfileRepository;

    /// <summary>
    /// Khởi tạo use case cập nhật Hồ sơ người nhận EndUser.
    /// </summary>
    /// <param name="endUserProfileRepository">Repository hồ sơ EndUser.</param>
    public UpdateEndUserProfileUseCase(IEndUserProfileRepository endUserProfileRepository)
    {
        _endUserProfileRepository = endUserProfileRepository;
    }

    /// <summary>
    /// Xử lý yêu cầu cập nhật Hồ sơ người nhận EndUser.
    /// </summary>
    /// <param name="id">Mã định danh hồ sơ.</param>
    /// <param name="request">Yêu cầu cập nhật.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả cập nhật hồ sơ.</returns>
    public async Task<AppResult<EndUserProfileDto>> HandleAsync(
        Guid id,
        UpdateEndUserProfileAppRequest? request,
        CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            return AppResult<EndUserProfileDto>.Validation(new Dictionary<string, string[]>
            {
                ["id"] = ["Id is required."]
            });
        }

        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (request is null)
        {
            errors["request"] = ["Request body is required."];
            return AppResult<EndUserProfileDto>.Validation(errors);
        }

        var displayName = request.DisplayName?.Trim();
        if (string.IsNullOrWhiteSpace(displayName))
        {
            errors["displayName"] = ["DisplayName is required."];
        }

        if (errors.Count > 0)
        {
            return AppResult<EndUserProfileDto>.Validation(errors);
        }

        var profile = await _endUserProfileRepository.GetByIdAsync(id, cancellationToken);
        if (profile is null)
        {
            return AppResult<EndUserProfileDto>.NotFound();
        }

        var keycloakSubject = request.KeycloakSubject?.Trim();
        if (!string.IsNullOrWhiteSpace(keycloakSubject)
            && !string.Equals(keycloakSubject, profile.KeycloakSubject, StringComparison.Ordinal)
            && await _endUserProfileRepository.ExistsByKeycloakSubjectAsync(keycloakSubject, id, cancellationToken))
        {
            return AppResult<EndUserProfileDto>.Conflict();
        }

        profile.Update(displayName!, request.Email, request.PhoneNumber);
        if (!string.IsNullOrWhiteSpace(keycloakSubject))
        {
            profile.LinkKeycloakSubject(keycloakSubject);
        }

        await _endUserProfileRepository.SaveChangesAsync(cancellationToken);

        return AppResult<EndUserProfileDto>.Ok(EndUserProfileMapping.ToDto(profile));
    }
}
