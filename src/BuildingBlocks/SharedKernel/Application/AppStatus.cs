namespace BuildingBlocks.SharedKernel.Application;

/// <summary>
/// Trạng thái kết quả xử lý dùng chung ở tầng Application cho các module.
/// </summary>
public enum AppStatus
{
    /// <summary>
    /// Xử lý thành công.
    /// </summary>
    Ok,

    /// <summary>
    /// Tạo mới thành công.
    /// </summary>
    Created,

    /// <summary>
    /// Dữ liệu không hợp lệ.
    /// </summary>
    ValidationError,

    /// <summary>
    /// Không tìm thấy dữ liệu.
    /// </summary>
    NotFound,

    /// <summary>
    /// Xung đột dữ liệu.
    /// </summary>
    Conflict,

    /// <summary>
    /// Không được xác thực hoặc thông tin xác thực không hợp lệ.
    /// </summary>
    Unauthorized,

    /// <summary>
    /// Không có quyền truy cập.
    /// </summary>
    Forbidden
}
