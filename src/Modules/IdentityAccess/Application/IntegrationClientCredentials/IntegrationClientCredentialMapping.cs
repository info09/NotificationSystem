using IdentityAccess.Domain.IntegrationClientCredentials;

namespace IdentityAccess.Application.IntegrationClientCredentials;

/// <summary>
/// Cung cấp hàm ánh xạ cho Thông tin xác thực IntegrationClient.
/// </summary>
internal static class IntegrationClientCredentialMapping
{
    /// <summary>
    /// Ánh xạ thực thể Thông tin xác thực IntegrationClient sang DTO.
    /// </summary>
    /// <param name="credential">Thực thể credential.</param>
    /// <returns>DTO credential.</returns>
    public static IntegrationClientCredentialDto ToDto(IntegrationClientCredential credential) =>
        new(
            credential.Id,
            credential.UserAccountId,
            credential.ClientId,
            credential.Status.ToString(),
            credential.CreatedAtUtc,
            credential.ExpiresAtUtc,
            credential.RevokedAtUtc,
            credential.LastRotatedAtUtc);
}
