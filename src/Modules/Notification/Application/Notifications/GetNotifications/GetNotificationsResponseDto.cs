namespace Notification.Application.Notifications.GetNotifications;

/// <summary>
/// DTO phản hồi danh sách Thông báo có phân trang.
/// </summary>
/// <param name="Items">Danh sách Thông báo.</param>
/// <param name="TotalCount">Tổng số bản ghi.</param>
/// <param name="Page">Số trang hiện tại.</param>
/// <param name="PageSize">Kích thước trang.</param>
public sealed record GetNotificationsResponseDto(
    IReadOnlyList<NotificationItemResponseDto> Items,
    int TotalCount,
    int Page,
    int PageSize);
