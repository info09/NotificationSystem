namespace BuildingBlocks.SharedKernel.Application;

/// <summary>
/// Kết quả xử lý chuẩn dùng chung của tầng Application cho các module.
/// </summary>
/// <typeparam name="T">Kiểu dữ liệu trả về.</typeparam>
/// <param name="Status">Trạng thái kết quả.</param>
/// <param name="Value">Giá trị trả về khi thành công.</param>
/// <param name="ValidationErrors">Danh sách lỗi kiểm tra dữ liệu.</param>
public sealed record AppResult<T>(
    AppStatus Status,
    T? Value,
    IReadOnlyDictionary<string, string[]>? ValidationErrors)
{
    /// <summary>
    /// Tạo kết quả thành công.
    /// </summary>
    /// <param name="value">Giá trị trả về.</param>
    /// <returns>Kết quả thành công.</returns>
    public static AppResult<T> Ok(T value) =>
        new(AppStatus.Ok, value, null);

    /// <summary>
    /// Tạo kết quả tạo mới thành công.
    /// </summary>
    /// <param name="value">Giá trị trả về.</param>
    /// <returns>Kết quả tạo mới thành công.</returns>
    public static AppResult<T> Created(T value) =>
        new(AppStatus.Created, value, null);

    /// <summary>
    /// Tạo kết quả lỗi kiểm tra dữ liệu.
    /// </summary>
    /// <param name="errors">Danh sách lỗi theo trường.</param>
    /// <returns>Kết quả lỗi kiểm tra dữ liệu.</returns>
    public static AppResult<T> Validation(IReadOnlyDictionary<string, string[]> errors) =>
        new(AppStatus.ValidationError, default, errors);

    /// <summary>
    /// Tạo kết quả không tìm thấy dữ liệu.
    /// </summary>
    /// <returns>Kết quả không tìm thấy.</returns>
    public static AppResult<T> NotFound() =>
        new(AppStatus.NotFound, default, null);

    /// <summary>
    /// Tạo kết quả xung đột dữ liệu.
    /// </summary>
    /// <returns>Kết quả xung đột dữ liệu.</returns>
    public static AppResult<T> Conflict() =>
        new(AppStatus.Conflict, default, null);

    /// <summary>
    /// Tạo kết quả không được xác thực.
    /// </summary>
    /// <returns>Kết quả không được xác thực.</returns>
    public static AppResult<T> Unauthorized() =>
        new(AppStatus.Unauthorized, default, null);

    /// <summary>
    /// Tạo kết quả không có quyền truy cập.
    /// </summary>
    /// <returns>Kết quả không có quyền truy cập.</returns>
    public static AppResult<T> Forbidden() =>
        new(AppStatus.Forbidden, default, null);
}
