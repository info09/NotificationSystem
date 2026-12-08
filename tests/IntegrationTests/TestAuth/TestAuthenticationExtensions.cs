using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace IntegrationTests.TestAuth;

/// <summary>
/// Tiện ích cấu hình xác thực test (ST-P14-09, phương án Lai) cho các test chức năng:
/// đặt <see cref="TestAuthenticationHandler.SchemeName"/> làm scheme mặc định để JwtBearer (Keycloak)
/// không chạy và không gọi mạng, đồng thời cấp một Authority Keycloak giả để việc đăng ký auth sản phẩm
/// (vốn ném lỗi khi thiếu <c>Keycloak:Authority</c> — DEC-025) không thất bại khi khởi động.
/// </summary>
public static class TestAuthenticationExtensions
{
    /// <summary>Authority Keycloak giả, không kết nối mạng (JwtBearer không được dùng vì default scheme là Test).</summary>
    public const string DummyKeycloakAuthority = "http://localhost:9/realms/notification-system-test";

    /// <summary>
    /// Cấu hình factory dùng TestAuthHandler: cấp Authority giả rồi ghi đè default scheme sang Test.
    /// </summary>
    /// <param name="builder">WebHostBuilder của WebApplicationFactory.</param>
    /// <returns>Builder để chuỗi cấu hình.</returns>
    public static IWebHostBuilder UseTestAuthentication(this IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.UseSetting("Keycloak:Authority", DummyKeycloakAuthority);
        builder.UseSetting("Keycloak:RequireHttpsMetadata", "false");

        builder.ConfigureTestServices(services =>
        {
            // Đăng ký sau ConfigureServices sản phẩm ⇒ hành động cấu hình này chạy cuối ⇒ default scheme = Test.
            services.AddAuthentication(TestAuthenticationHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(
                    TestAuthenticationHandler.SchemeName, static _ => { });
        });

        return builder;
    }

    /// <summary>
    /// Gắn header xác thực test (vai trò + subject) thay cho Bearer token.
    /// </summary>
    /// <param name="request">Request HTTP.</param>
    /// <param name="role">Vai trò RBAC (ví dụ <c>RbacRoles.IntegrationClient</c>); có thể nhiều, cách nhau dấu phẩy.</param>
    /// <param name="subject">Subject (sub) của người gọi.</param>
    public static void AddTestAuth(this HttpRequestMessage request, string role, string subject)
    {
        ArgumentNullException.ThrowIfNull(request);

        request.Headers.Add(TestAuthenticationHandler.RoleHeaderName, role);
        request.Headers.Add(TestAuthenticationHandler.SubjectHeaderName, subject);
    }
}
