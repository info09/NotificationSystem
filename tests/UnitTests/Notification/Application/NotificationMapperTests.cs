using Notification.Application.Notifications;
using DomainNotification = global::Notification.Domain.Notification;
using NotificationChannel = global::Notification.Domain.NotificationChannel;

namespace UnitTests.Notification.Application;

/// <summary>
/// Unit test cho bộ ánh xạ Notification.
/// </summary>
public sealed class NotificationMapperTests
{
    /// <summary>
    /// Kiểm tra MapToDto ánh xạ đúng các trường.
    /// </summary>
    [Fact]
    public void MapToDto_WithNotification_ReturnsDto()
    {
        var notification = CreateNotification();

        var dto = NotificationMapper.MapToDto(notification);

        Assert.Equal(notification.Id, dto.Id);
        Assert.Equal(notification.Recipient.Value, dto.Recipient);
        Assert.Equal(notification.Channel, dto.Channel);
        Assert.Equal(notification.Status, dto.Status);
        Assert.Equal(notification.Content, dto.Content);
        Assert.Equal(notification.NotificationTemplateId, dto.NotificationTemplateId);
        Assert.Equal(notification.CreatedAt, dto.CreatedAt);
    }

    /// <summary>
    /// Kiểm tra MapToItemResponse ánh xạ đúng các trường chuỗi.
    /// </summary>
    [Fact]
    public void MapToItemResponse_WithNotification_ReturnsResponseDto()
    {
        var notification = CreateNotification();

        var dto = NotificationMapper.MapToItemResponse(notification);

        Assert.Equal(notification.Id, dto.Id);
        Assert.Equal(notification.Recipient.Value, dto.Recipient);
        Assert.Equal(notification.Channel.ToString(), dto.Channel);
        Assert.Equal(notification.Status.ToString(), dto.Status);
        Assert.Equal(notification.Content, dto.Content);
        Assert.Equal(notification.NotificationTemplateId, dto.NotificationTemplateId);
        Assert.Equal(notification.CreatedAt, dto.CreatedAt);
    }

    private static DomainNotification CreateNotification()
    {
        return DomainNotification.Create(
            Guid.NewGuid(),
            new global::Notification.Domain.Recipient("user@example.com"),
            NotificationChannel.Email,
            "Hello",
            Guid.NewGuid(),
            "scope-1",
            "key-1",
            new DateTime(2026, 4, 28, 10, 0, 0, DateTimeKind.Utc));
    }
}
