using Microsoft.Extensions.Configuration;

namespace IdentityAccess.Infrastructure.Security;

/// <summary>
/// Tùy chọn cấu hình JWT dùng chung cho phát hành và kiểm tra token.
/// </summary>
/// <param name="Issuer">Issuer của token.</param>
/// <param name="Audience">Audience của token.</param>
/// <param name="SigningKey">Khóa ký đối xứng.</param>
/// <param name="AccessTokenMinutes">Thời hạn access token (phút).</param>
public sealed record JwtOptions(
    string Issuer,
    string Audience,
    string SigningKey,
    int AccessTokenMinutes)
{
    /// <summary>
    /// Thời hạn access token mặc định (phút) khi cấu hình không hợp lệ.
    /// </summary>
    public const int DefaultAccessTokenMinutes = 60;

    /// <summary>
    /// Đọc cấu hình JWT từ nhiều nguồn với thứ tự ưu tiên thống nhất và validate bắt buộc.
    /// </summary>
    /// <param name="configuration">Cấu hình ứng dụng.</param>
    /// <returns>Tùy chọn cấu hình JWT đã validate.</returns>
    /// <exception cref="InvalidOperationException">Khi thiếu issuer/audience/signing key.</exception>
    public static JwtOptions FromConfiguration(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var issuer = configuration["JWT_ISSUER"]
            ?? configuration["Jwt:Issuer"]
            ?? configuration["JwtBearer:Issuer"];
        if (string.IsNullOrWhiteSpace(issuer))
        {
            throw new InvalidOperationException("JWT issuer configuration is missing. Configure 'JWT_ISSUER'.");
        }

        var audience = configuration["JWT_AUDIENCE"]
            ?? configuration["Jwt:Audience"]
            ?? configuration["JwtBearer:Audience"];
        if (string.IsNullOrWhiteSpace(audience))
        {
            throw new InvalidOperationException("JWT audience configuration is missing. Configure 'JWT_AUDIENCE'.");
        }

        var signingKey = configuration["JWT_SIGNING_KEY"]
            ?? configuration["Jwt:SigningKey"]
            ?? configuration["JwtBearer:SigningKey"];
        if (string.IsNullOrWhiteSpace(signingKey))
        {
            throw new InvalidOperationException("JWT signing key configuration is missing. Configure 'JWT_SIGNING_KEY'.");
        }

        var accessTokenMinutes = int.TryParse(configuration["JWT_ACCESS_TOKEN_MINUTES"], out var minutes) && minutes > 0
            ? minutes
            : DefaultAccessTokenMinutes;

        return new JwtOptions(issuer, audience, signingKey, accessTokenMinutes);
    }
}
