using IdentityAccess.Application.Abstractions;
using IdentityAccess.Domain.UserAccounts;
using BuildingBlocks.SharedKernel.Application;

namespace IdentityAccess.Application.UserAccounts;

/// <summary>
/// Use case xóa Tài khoản người dùng theo chính sách.
/// </summary>
public sealed class DeleteUserAccountUseCase
{
    private readonly IUserAccountRepository _userAccountRepository;

    /// <summary>
    /// Khởi tạo use case xóa Tài khoản người dùng.
    /// </summary>
    /// <param name="userAccountRepository">Repository tài khoản người dùng.</param>
    public DeleteUserAccountUseCase(IUserAccountRepository userAccountRepository)
    {
        _userAccountRepository = userAccountRepository;
    }

    /// <summary>
    /// Xử lý yêu cầu xóa Tài khoản người dùng.
    /// </summary>
    /// <param name="id">Mã định danh tài khoản.</param>
    /// <param name="caller">Ngữ cảnh người gọi.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả xóa tài khoản.</returns>
    public async Task<AppResult<UserAccountDto>> HandleAsync(
        Guid id,
        IdentityAccessCallerContext caller,
        CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            return AppResult<UserAccountDto>.Validation(new Dictionary<string, string[]>
            {
                ["id"] = ["Id is required."]
            });
        }

        if (string.Equals(caller.Subject, id.ToString(), StringComparison.OrdinalIgnoreCase))
        {
            return AppResult<UserAccountDto>.Validation(new Dictionary<string, string[]>
            {
                ["id"] = ["Cannot delete the current account."]
            });
        }

        var account = await _userAccountRepository.GetByIdAsync(id, cancellationToken);
        if (account is null || account.Status == UserAccountStatus.Deleted)
        {
            return AppResult<UserAccountDto>.NotFound();
        }

        account.MarkDeleted();
        await _userAccountRepository.SaveChangesAsync(cancellationToken);
        return AppResult<UserAccountDto>.Ok(UserAccountMapping.ToDto(account));
    }
}
