using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IntegrationTests.TestAuth;

/// <summary>
/// Handler xác thực CHỈ DÙNG TRONG TEST (không thuộc code sản phẩm): đóng dấu vai trò/subject từ header
/// <c>X-Test-Role</c>/<c>X-Test-Sub</c> để các test chức năng qua được RBAC mà không cần Keycloak thật
/// từng test (ST-P14-09, phương án Lai). Test auth "thật" (validate token, client credentials) vẫn dùng
/// Keycloak qua <c>KeycloakTestcontainerFixture</c>.
/// </summary>
public sealed class TestAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    /// <summary>Tên scheme test (đặt làm default scheme khi cấu hình factory để JwtBearer không chạy).</summary>
    public const string SchemeName = "Test";

    /// <summary>Header mang (các) vai trò RBAC, phân tách bằng dấu phẩy.</summary>
    public const string RoleHeaderName = "X-Test-Role";

    /// <summary>Header mang subject (sub) của người gọi.</summary>
    public const string SubjectHeaderName = "X-Test-Sub";

    public TestAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var hasRole = Request.Headers.TryGetValue(RoleHeaderName, out var roleValues);
        var hasSubject = Request.Headers.TryGetValue(SubjectHeaderName, out var subjectValues);

        if (!hasRole && !hasSubject)
        {
            // Không có header test → coi như chưa xác thực để giữ đúng hành vi 401 (DEC-025).
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var subject = hasSubject && !string.IsNullOrWhiteSpace(subjectValues.ToString())
            ? subjectValues.ToString()
            : "test-subject";

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, subject),
            new("sub", subject),
            new(ClaimTypes.Name, subject)
        };

        if (hasRole)
        {
            foreach (var role in roleValues.ToString()
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }
        }

        var identity = new ClaimsIdentity(claims, SchemeName, ClaimTypes.Name, ClaimTypes.Role);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
