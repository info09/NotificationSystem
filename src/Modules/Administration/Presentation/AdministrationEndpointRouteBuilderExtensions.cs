using Administration.Application;
using Administration.Application.AuditLogs;
using Administration.Application.Dashboard;
using Administration.Application.DeadLetterQueue;
using BuildingBlocks.SharedKernel.Api;
using BuildingBlocks.SharedKernel.Constants;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using System.Security.Claims;
using BuildingBlocks.SharedKernel.Application;

using static BuildingBlocks.SharedKernel.Api.AppResultHttpMapper;
namespace Administration.Presentation;

/// <summary>
/// Phương thức mở rộng ánh xạ endpoint cho module Administration.
/// </summary>
public static class AdministrationEndpointRouteBuilderExtensions
{
    /// <summary>
    /// Đăng ký các endpoint Administration vào route builder.
    /// </summary>
    /// <param name="endpoints">Route builder của ứng dụng.</param>
    /// <returns>Route builder để chuỗi cấu hình.</returns>
    public static IEndpointRouteBuilder MapAdministrationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints.MapGet("/api/admin/dashboard/summary", HandleGetDashboardSummaryAsync)
            .WithName("GetDashboardSummary")
            .WithSummary("Tổng hợp dữ liệu Tổng quan vận hành")
            .WithTags("Administration")
            .RequireAuthorization(RbacPolicies.NotificationRead);

        endpoints.MapGet("/api/admin/dead-letter-queues/{queueName}/messages", HandleGetDeadLetterMessagesAsync)
            .WithName("GetDeadLetterMessages")
            .WithSummary("Truy vấn Thông điệp trong Hàng đợi thư chết")
            .WithTags("Administration")
            .RequireAuthorization(RbacPolicies.DeadLetterQueueRead);

        endpoints.MapPost("/api/admin/dead-letter-queues/{queueName}/messages/{messageId}/resend", HandleResendDeadLetterMessageAsync)
            .WithName("ResendDeadLetterMessage")
            .WithSummary("Gửi lại Thông điệp từ Hàng đợi thư chết")
            .WithTags("Administration")
            .RequireAuthorization(RbacPolicies.DeadLetterQueueResend);

        endpoints.MapGet("/api/admin/audit-logs", HandleGetAuditLogsAsync)
            .WithName("GetAuditLogs")
            .WithSummary("Truy vấn Nhật ký kiểm toán")
            .WithTags("Administration")
            .RequireAuthorization(RbacPolicies.AuditLogRead);

        return endpoints;
    }

    /// <summary>
    /// Xử lý yêu cầu truy vấn tổng hợp dữ liệu Tổng quan.
    /// </summary>
    /// <param name="useCase">Use case tổng hợp dữ liệu Tổng quan.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP của truy vấn tổng hợp.</returns>
    private static async Task<IResult> HandleGetDashboardSummaryAsync(
        GetDashboardSummaryUseCase useCase,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(cancellationToken);
        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu truy vấn danh sách Thông điệp trong Hàng đợi thư chết.
    /// </summary>
    /// <param name="queueName">Tên Hàng đợi thư chết.</param>
    /// <param name="limit">Số lượng tối đa.</param>
    /// <param name="useCase">Use case truy vấn Hàng đợi thư chết.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP của truy vấn.</returns>
    private static async Task<IResult> HandleGetDeadLetterMessagesAsync(
        string queueName,
        int? limit,
        GetDeadLetterMessagesUseCase useCase,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(queueName, limit, cancellationToken);
        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu gửi lại Thông điệp từ Hàng đợi thư chết.
    /// </summary>
    /// <param name="queueName">Tên Hàng đợi thư chết.</param>
    /// <param name="messageId">Mã định danh Thông điệp.</param>
    /// <param name="request">Dữ liệu yêu cầu gửi lại.</param>
    /// <param name="user">Thông tin người dùng hiện tại.</param>
    /// <param name="useCase">Use case gửi lại Thông điệp.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP của thao tác gửi lại.</returns>
    private static async Task<IResult> HandleResendDeadLetterMessageAsync(
        string queueName,
        string messageId,
        ResendDeadLetterMessageRequest? request,
        ClaimsPrincipal user,
        ResendDeadLetterMessageUseCase useCase,
        CancellationToken cancellationToken)
    {
        var caller = CreateCallerContext(user);
        var result = await useCase.HandleAsync(queueName, messageId, request, caller, cancellationToken);
        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu truy vấn Nhật ký kiểm toán.
    /// </summary>
    /// <param name="action">Hành động lọc.</param>
    /// <param name="targetType">Loại đối tượng lọc.</param>
    /// <param name="actorUserId">Người thực hiện lọc.</param>
    /// <param name="fromUtc">Thời điểm bắt đầu (UTC).</param>
    /// <param name="toUtc">Thời điểm kết thúc (UTC).</param>
    /// <param name="page">Số trang.</param>
    /// <param name="pageSize">Kích thước trang.</param>
    /// <param name="useCase">Use case truy vấn Nhật ký kiểm toán.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP của truy vấn.</returns>
    private static async Task<IResult> HandleGetAuditLogsAsync(
        string? action,
        string? targetType,
        string? actorUserId,
        DateTime? fromUtc,
        DateTime? toUtc,
        int? page,
        int? pageSize,
        GetAuditLogsUseCase useCase,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(
            action,
            targetType,
            actorUserId,
            fromUtc,
            toUtc,
            page ?? 1,
            pageSize ?? 20,
            cancellationToken);
        return ToHttpResult(result);
    }

    /// <summary>
    /// Tạo ngữ cảnh người gọi từ thông tin claims.
    /// </summary>
    /// <param name="user">Thông tin người dùng hiện tại.</param>
    /// <returns>Ngữ cảnh người gọi.</returns>
    private static AdministrationCallerContext CreateCallerContext(ClaimsPrincipal user)
    {
        var subject = user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? user.FindFirstValue("sub");
        var roles = user.Claims
            .Where(claim => claim.Type == ClaimTypes.Role)
            .Select(claim => claim.Value)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var correlationId = user.FindFirstValue("correlation_id");

        return new AdministrationCallerContext(subject, roles, correlationId);
    }
}
