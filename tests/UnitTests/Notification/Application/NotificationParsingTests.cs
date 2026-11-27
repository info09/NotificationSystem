using Notification.Application.Notifications;
using NotificationChannel = global::Notification.Domain.NotificationChannel;

namespace UnitTests.Notification.Application;

/// <summary>
/// Unit test cho bộ phân tích dữ liệu Notification.
/// </summary>
public sealed class NotificationParsingTests
{
    /// <summary>
    /// Kiểm tra phân tích kênh Email hợp lệ.
    /// </summary>
    [Fact]
    public void TryParseChannel_WithEmail_ReturnsTrue()
    {
        var result = NotificationParsing.TryParseChannel("email", out var channel);

        Assert.True(result);
        Assert.Equal(NotificationChannel.Email, channel);
    }

    /// <summary>
    /// Kiểm tra phân tích kênh InApp hợp lệ không phân biệt hoa thường.
    /// </summary>
    [Fact]
    public void TryParseChannel_WithInApp_ReturnsTrue()
    {
        var result = NotificationParsing.TryParseChannel("INAPP", out var channel);

        Assert.True(result);
        Assert.Equal(NotificationChannel.InApp, channel);
    }

    /// <summary>
    /// Kiểm tra kênh không hợp lệ trả về false.
    /// </summary>
    [Fact]
    public void TryParseChannel_WithInvalidValue_ReturnsFalse()
    {
        var result = NotificationParsing.TryParseChannel("sms", out var channel);

        Assert.False(result);
        Assert.Equal(default, channel);
    }

    /// <summary>
    /// Kiểm tra phân tích thời gian hợp lệ trả về UTC.
    /// </summary>
    [Fact]
    public void TryParseUtcDateTime_WithValidValue_ReturnsUtcDateTime()
    {
        var result = NotificationParsing.TryParseUtcDateTime("2026-04-28T10:00:00+07:00", out var utcDateTime);

        Assert.True(result);
        Assert.Equal(DateTimeKind.Utc, utcDateTime.Kind);
        Assert.Equal(new DateTime(2026, 4, 28, 3, 0, 0, DateTimeKind.Utc), utcDateTime);
    }

    /// <summary>
    /// Kiểm tra thời gian không hợp lệ trả về false.
    /// </summary>
    [Fact]
    public void TryParseUtcDateTime_WithInvalidValue_ReturnsFalse()
    {
        var result = NotificationParsing.TryParseUtcDateTime("not-a-date", out var utcDateTime);

        Assert.False(result);
        Assert.Equal(default, utcDateTime);
    }
}
