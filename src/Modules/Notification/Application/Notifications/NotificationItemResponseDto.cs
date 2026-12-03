namespace Notification.Application.Notifications;

/// <summary>
/// DTO phản hồi thông tin một Thông báo.
/// </summary>
/// <param name="Id">Mã định danh Thông báo.</param>
/// <param name="Recipient">Người nhận Thông báo.</param>
/// <param name="Channel">Kênh gửi Thông báo.</param>
/// <param name="Status">Trạng thái Thông báo.</param>
/// <param name="Content">Nội dung Thông báo.</param>
/// <param name="NotificationTemplateId">Mã Mẫu thông báo liên kết.</param>
/// <param name="CreatedAt">Thời điểm tạo Thông báo.</param>
public sealed record NotificationItemResponseDto(
    Guid Id,
    string Recipient,
    string Channel,
    string Status,
    string? Content,
    Guid? NotificationTemplateId,
    DateTime CreatedAt);
