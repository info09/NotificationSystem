using Microsoft.Extensions.Configuration;

namespace IdentityAccess.Infrastructure.Security;

/// <summary>
/// Tùy chọn cấu hình xác thực token do Keycloak (IdP) phát: validate RS256 qua JWKS của realm,
/// đúng issuer/audience (DEC-010/DEC-025). Đây là chế độ xác thực DUY NHẤT; khi không cấu hình
/// Authority, việc đăng ký JWT Bearer ném lỗi (nhánh HS256 nội bộ đã gỡ ở ST-P14-09).
/// </summary>
/// <param name="Authority">Authority/issuer của realm Keycloak (ví dụ http://keycloak:8080/realms/notification-system).</param>
/// <param name="Audience">Audience bắt buộc trên token (nếu rỗng thì không validate audience).</param>
/// <param name="MetadataAddress">Địa chỉ OIDC metadata tùy chọn (mặc định suy ra từ Authority).</param>
/// <param name="RequireHttpsMetadata">Bắt buộc HTTPS khi lấy metadata (mặc định true; dev đặt false).</param>
public sealed record KeycloakAuthenticationOptions(
    string Authority,
    string? Audience,
    string? MetadataAddress,
    bool RequireHttpsMetadata)
{
    /// <summary>
    /// Đọc cấu hình Keycloak từ configuration. Trả về null khi chưa cấu hình Authority
    /// (nghĩa là hệ thống vẫn chạy chế độ JWT nội bộ HS256 trong giai đoạn chuyển tiếp).
    /// </summary>
    /// <param name="configuration">Cấu hình ứng dụng.</param>
    /// <returns>Tùy chọn Keycloak đã đọc, hoặc null nếu chưa cấu hình.</returns>
    public static KeycloakAuthenticationOptions? FromConfiguration(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var authority = configuration["Keycloak:Authority"]
            ?? configuration["KEYCLOAK_AUTHORITY"];
        if (string.IsNullOrWhiteSpace(authority))
        {
            return null;
        }

        var audience = configuration["Keycloak:Audience"]
            ?? configuration["KEYCLOAK_AUDIENCE"];

        var metadataAddress = configuration["Keycloak:MetadataAddress"]
            ?? configuration["KEYCLOAK_METADATA_ADDRESS"];

        var requireHttpsMetadata = true;
        var requireHttpsRaw = configuration["Keycloak:RequireHttpsMetadata"]
            ?? configuration["KEYCLOAK_REQUIRE_HTTPS_METADATA"];
        if (bool.TryParse(requireHttpsRaw, out var parsed))
        {
            requireHttpsMetadata = parsed;
        }

        return new KeycloakAuthenticationOptions(
            authority,
            string.IsNullOrWhiteSpace(audience) ? null : audience,
            string.IsNullOrWhiteSpace(metadataAddress) ? null : metadataAddress,
            requireHttpsMetadata);
    }
}
