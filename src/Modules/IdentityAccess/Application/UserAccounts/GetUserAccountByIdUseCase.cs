using IdentityAccess.Application.Abstractions;
using IdentityAccess.Domain.UserAccounts;
using BuildingBlocks.SharedKernel.Application;

namespace IdentityAccess.Application.UserAccounts;

/// <summary>
/// Use case lấy chi tiết Tài khoản người dùng.
/// </summary>
public sealed class GetUserAccountByIdUseCase
{
    private readonly IUserAccountRepository _userAccountRepository;

    /// <summary>
    /// Khởi tạo use case lấy chi tiết Tài khoản người dùng.
    /// </summary>
    /// <param name="userAccountRepository">Repository tài khoản người dùng.</param>
    public GetUserAccountByIdUseCase(IUserAccountRepository userAccountRepository)
    {
        _userAccountRepository = userAccountRepository;
    }

    /// <summary>
    /// Xử lý yêu cầu lấy chi tiết Tài khoản người dùng.
    /// </summary>
    /// <param name="id">Mã định danh tài khoản.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả truy vấn chi tiết.</returns>
    public async Task<AppResult<UserAccountDto>> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            return AppResult<UserAccountDto>.Validation(new Dictionary<string, string[]>
            {
                ["id"] = ["Id is required."]
            });
        }

        var account = await _userAccountRepository.GetByIdAsync(id, cancellationToken);
        if (account is null || account.Status == UserAccountStatus.Deleted)
        {
            return AppResult<UserAccountDto>.NotFound();
        }

        return AppResult<UserAccountDto>.Ok(UserAccountMapping.ToDto(account));
    }
}
