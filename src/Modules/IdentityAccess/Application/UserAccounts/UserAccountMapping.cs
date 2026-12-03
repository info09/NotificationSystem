using IdentityAccess.Domain.UserAccounts;

namespace IdentityAccess.Application.UserAccounts;

/// <summary>
/// Cung cấp hàm ánh xạ cho Tài khoản người dùng.
/// </summary>
internal static class UserAccountMapping
{
    /// <summary>
    /// Ánh xạ thực thể Tài khoản người dùng sang DTO.
    /// </summary>
    /// <param name="account">Thực thể tài khoản.</param>
    /// <returns>DTO tài khoản.</returns>
    public static UserAccountDto ToDto(UserAccount account) =>
        new(
            account.Id,
            account.UserName,
            account.Email,
            account.DisplayName,
            account.Role.ToString(),
            account.Status.ToString(),
            account.CreatedAtUtc,
            account.UpdatedAtUtc);
}
