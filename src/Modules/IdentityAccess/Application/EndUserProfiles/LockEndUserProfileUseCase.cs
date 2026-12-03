using IdentityAccess.Application.Abstractions;
using BuildingBlocks.SharedKernel.Application;

namespace IdentityAccess.Application.EndUserProfiles;

/// <summary>
/// Use case khóa Hồ sơ người nhận EndUser.
/// </summary>
public sealed class LockEndUserProfileUseCase
{
    private readonly IEndUserProfileRepository _endUserProfileRepository;

    /// <summary>
    /// Khởi tạo use case khóa Hồ sơ người nhận EndUser.
    /// </summary>
    /// <param name="endUserProfileRepository">Repository hồ sơ EndUser.</param>
    public LockEndUserProfileUseCase(IEndUserProfileRepository endUserProfileRepository)
    {
        _endUserProfileRepository = endUserProfileRepository;
    }

    /// <summary>
    /// Xử lý yêu cầu khóa Hồ sơ người nhận EndUser.
    /// </summary>
    /// <param name="id">Mã định danh hồ sơ.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả khóa hồ sơ.</returns>
    public async Task<AppResult<EndUserProfileDto>> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            return AppResult<EndUserProfileDto>.Validation(new Dictionary<string, string[]>
            {
                ["id"] = ["Id is required."]
            });
        }

        var profile = await _endUserProfileRepository.GetByIdAsync(id, cancellationToken);
        if (profile is null)
        {
            return AppResult<EndUserProfileDto>.NotFound();
        }

        profile.Lock();
        await _endUserProfileRepository.SaveChangesAsync(cancellationToken);

        return AppResult<EndUserProfileDto>.Ok(EndUserProfileMapping.ToDto(profile));
    }
}
