using Notification.Application.Notifications;

namespace UnitTests.Notification.Application;

/// <summary>
/// Unit test cho bộ xác định phạm vi truy cập Notification.
/// </summary>
public sealed class NotificationAccessTests
{
    /// <summary>
    /// Kiểm tra vai trò đặc quyền trả về phạm vi toàn cục.
    /// </summary>
    [Theory]
    [InlineData("SystemAdministrator")]
    [InlineData("BusinessOperator")]
    public void GetScopeRestriction_WithPrivilegedRole_ReturnsNull(string role)
    {
        var caller = new NotificationCallerContext("user-1", [role]);

        var scope = NotificationAccess.GetScopeRestriction(caller);

        Assert.Null(scope);
    }

    /// <summary>
    /// Kiểm tra người gọi không đặc quyền trả về Subject.
    /// </summary>
    [Fact]
    public void GetScopeRestriction_WithNonPrivilegedRole_ReturnsSubject()
    {
        var caller = new NotificationCallerContext("user-1", ["IntegrationClient"]);

        var scope = NotificationAccess.GetScopeRestriction(caller);

        Assert.Equal("user-1", scope);
    }

    /// <summary>
    /// Kiểm tra người gọi null trả về null.
    /// </summary>
    [Fact]
    public void GetScopeRestriction_WithNullCaller_ReturnsNull()
    {
        var scope = NotificationAccess.GetScopeRestriction(null);

        Assert.Null(scope);
    }
}
