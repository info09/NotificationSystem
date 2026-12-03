namespace Notification.Application.Notifications.CreateNotification;

/// <summary>
/// DTO phản hồi khi tạo Thông báo.
/// </summary>
/// <param name="NotificationId">Mã định danh Thông báo.</param>
/// <param name="Status">Trạng thái Thông báo.</param>
public sealed record CreateNotificationResponseDto(Guid NotificationId, string Status);
