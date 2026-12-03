using BuildingBlocks.SharedKernel.Api;
using BuildingBlocks.SharedKernel.Auditing;
using IdentityAccess.Application;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace IdentityAccess.Presentation;

/// <summary>
/// Các tiện ích dùng chung cho endpoint của module IdentityAccess.
/// </summary>
internal static class IdentityAccessEndpointHelpers
{
    /// <summary>
    /// Tạo ngữ cảnh người gọi từ claims.
    /// </summary>
    /// <param name="user">Thông tin người dùng hiện tại.</param>
    /// <returns>Ngữ cảnh người gọi.</returns>
    internal static IdentityAccessCallerContext CreateCallerContext(ClaimsPrincipal user)
    {
        var subject = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
        var roles = user.Claims
            .Where(claim => claim.Type == ClaimTypes.Role)
            .Select(claim => claim.Value)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        return new IdentityAccessCallerContext(subject, roles);
    }

    /// <summary>
    /// Ghi Nhật ký kiểm toán cho thao tác nhạy cảm.
    /// </summary>
    /// <param name="auditLogRecorder">Bộ ghi Nhật ký kiểm toán.</param>
    /// <param name="user">Thông tin người dùng hiện tại.</param>
    /// <param name="action">Tên hành động.</param>
    /// <param name="targetType">Loại đối tượng tác động.</param>
    /// <param name="targetId">Mã đối tượng tác động.</param>
    /// <param name="result">Kết quả thao tác.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Task hoàn thành sau khi ghi.</returns>
    internal static Task RecordAuditAsync(
        IAuditLogRecorder auditLogRecorder,
        ClaimsPrincipal user,
        string action,
        string targetType,
        string targetId,
        string result,
        CancellationToken cancellationToken)
    {
        var actorUserId = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub") ?? "unknown";
        var actorRole = user.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Role)?.Value ?? string.Empty;

        return auditLogRecorder.RecordAsync(
            new AuditLogEntry(actorUserId, actorRole, action, targetType, targetId, result),
            cancellationToken);
    }

    /// <summary>
    /// Ghi Nhật ký kiểm toán khi thao tác thành công, với mã đối tượng cho trước (ví dụ từ route).
    /// </summary>
    /// <typeparam name="T">Kiểu dữ liệu kết quả.</typeparam>
    /// <param name="result">Kết quả xử lý tầng Application.</param>
    /// <param name="auditLogRecorder">Bộ ghi Nhật ký kiểm toán.</param>
    /// <param name="user">Thông tin người dùng hiện tại.</param>
    /// <param name="action">Tên hành động.</param>
    /// <param name="targetType">Loại đối tượng tác động.</param>
    /// <param name="targetId">Mã đối tượng tác động.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Task hoàn thành sau khi ghi (nếu thành công).</returns>
    internal static Task AuditOnSuccessAsync<T>(
        IdentityAccessAppResult<T> result,
        IAuditLogRecorder auditLogRecorder,
        ClaimsPrincipal user,
        string action,
        string targetType,
        string targetId,
        CancellationToken cancellationToken)
    {
        if (result.Status is IdentityAccessAppStatus.Ok or IdentityAccessAppStatus.Created)
        {
            return RecordAuditAsync(auditLogRecorder, user, action, targetType, targetId, "Success", cancellationToken);
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Ghi Nhật ký kiểm toán khi thao tác thành công, với mã đối tượng lấy từ giá trị kết quả.
    /// </summary>
    /// <typeparam name="T">Kiểu dữ liệu kết quả.</typeparam>
    /// <param name="result">Kết quả xử lý tầng Application.</param>
    /// <param name="auditLogRecorder">Bộ ghi Nhật ký kiểm toán.</param>
    /// <param name="user">Thông tin người dùng hiện tại.</param>
    /// <param name="action">Tên hành động.</param>
    /// <param name="targetType">Loại đối tượng tác động.</param>
    /// <param name="targetIdSelector">Hàm lấy mã đối tượng từ giá trị kết quả.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Task hoàn thành sau khi ghi (nếu thành công và có giá trị).</returns>
    internal static Task AuditOnSuccessAsync<T>(
        IdentityAccessAppResult<T> result,
        IAuditLogRecorder auditLogRecorder,
        ClaimsPrincipal user,
        string action,
        string targetType,
        Func<T, string> targetIdSelector,
        CancellationToken cancellationToken)
    {
        if (result.Status is IdentityAccessAppStatus.Ok or IdentityAccessAppStatus.Created && result.Value is not null)
        {
            return RecordAuditAsync(auditLogRecorder, user, action, targetType, targetIdSelector(result.Value), "Success", cancellationToken);
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Chuyển kết quả tầng Application sang kết quả HTTP.
    /// </summary>
    /// <typeparam name="T">Kiểu dữ liệu trả về.</typeparam>
    /// <param name="result">Kết quả xử lý.</param>
    /// <param name="createdLocationFactory">Hàm tạo đường dẫn tài nguyên khi tạo mới.</param>
    /// <returns>Kết quả HTTP tương ứng.</returns>
    internal static IResult ToHttpResult<T>(IdentityAccessAppResult<T> result, Func<T, string>? createdLocationFactory = null)
    {
        return result.Status switch
        {
            IdentityAccessAppStatus.Ok => Results.Ok(result.Value),
            IdentityAccessAppStatus.Created => createdLocationFactory is not null && result.Value is not null
                ? Results.Created(createdLocationFactory(result.Value), result.Value)
                : Results.Ok(result.Value),
            IdentityAccessAppStatus.ValidationError => Results.ValidationProblem(
                result.ValidationErrors ?? new Dictionary<string, string[]>(),
                title: "Validation Error",
                detail: "One or more validation errors occurred.",
                statusCode: StatusCodes.Status400BadRequest,
                extensions: new Dictionary<string, object?> { ["code"] = ApiProblemCodes.ValidationError }),
            IdentityAccessAppStatus.NotFound => Results.Problem(
                title: "Not Found",
                detail: "The requested resource was not found.",
                statusCode: StatusCodes.Status404NotFound,
                extensions: new Dictionary<string, object?> { ["code"] = ApiProblemCodes.NotFound }),
            IdentityAccessAppStatus.Conflict => Results.Problem(
                title: "Conflict",
                detail: "The request conflicts with the current state of the resource.",
                statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?> { ["code"] = ApiProblemCodes.Conflict }),
            IdentityAccessAppStatus.Unauthorized => Results.Problem(
                title: "Unauthorized",
                detail: "Authentication failed or credentials are invalid.",
                statusCode: StatusCodes.Status401Unauthorized,
                extensions: new Dictionary<string, object?> { ["code"] = ApiProblemCodes.Unauthorized }),
            _ => Results.Problem(
                title: "Unexpected Error",
                detail: "Unexpected application result status.",
                statusCode: StatusCodes.Status500InternalServerError,
                extensions: new Dictionary<string, object?> { ["code"] = ApiProblemCodes.UnexpectedError })
        };
    }
}
