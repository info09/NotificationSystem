using BuildingBlocks.SharedKernel.Api;
using BuildingBlocks.SharedKernel.Constants;
using Delivery.Application.DeliveryLogs;
using Delivery.Application.DeliveryLogs.GetNotificationDeliveryHistory;
using Delivery.Application.InAppNotifications;
using Delivery.Application.InAppNotifications.Access;
using Delivery.Application.InAppNotifications.GetInAppNotificationById;
using Delivery.Application.InAppNotifications.GetInAppNotifications;
using Delivery.Application.InAppNotifications.GetUnreadInAppNotificationCount;
using Delivery.Application.InAppNotifications.MarkInAppNotificationAsRead;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using System.Security.Claims;
using BuildingBlocks.SharedKernel.Application;

using static BuildingBlocks.SharedKernel.Api.AppResultHttpMapper;
namespace Delivery.Presentation;

/// <summary>
/// Phương thức mở rộng ánh xạ endpoint cho module Delivery.
/// </summary>
public static class DeliveryEndpointRouteBuilderExtensions
{
    private const int DefaultPage = 1;
    private const int DefaultPageSize = 20;

    /// <summary>
    /// Đăng ký các endpoint Thông báo trong ứng dụng vào route builder.
    /// </summary>
    /// <param name="endpoints">Route builder của ứng dụng.</param>
    /// <returns>Route builder để chuỗi cấu hình.</returns>
    public static IEndpointRouteBuilder MapDeliveryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints.MapGet("/api/in-app-notifications/unread-count", HandleGetUnreadCountAsync)
            .WithName("GetUnreadInAppNotificationCount")
            .WithSummary("Đếm số Thông báo trong ứng dụng chưa đọc")
            .WithTags("InAppNotification")
            .RequireAuthorization();

        endpoints.MapGet("/api/in-app-notifications", HandleGetInAppNotificationsAsync)
            .WithName("GetInAppNotifications")
            .WithSummary("Truy vấn danh sách Thông báo trong ứng dụng")
            .WithTags("InAppNotification")
            .RequireAuthorization();

        endpoints.MapGet("/api/in-app-notifications/{id:guid}", HandleGetInAppNotificationByIdAsync)
            .WithName("GetInAppNotificationById")
            .WithSummary("Lấy chi tiết Thông báo trong ứng dụng")
            .WithTags("InAppNotification")
            .RequireAuthorization();

        endpoints.MapPut("/api/in-app-notifications/{id:guid}/read", HandleMarkInAppNotificationAsReadAsync)
            .WithName("MarkInAppNotificationAsRead")
            .WithSummary("Đánh dấu Thông báo trong ứng dụng là đã đọc")
            .WithTags("InAppNotification")
            .RequireAuthorization();

        endpoints.MapGet("/api/notifications/{notificationId:guid}/delivery-history", HandleGetNotificationDeliveryHistoryAsync)
            .WithName("GetNotificationDeliveryHistory")
            .WithSummary("Truy vấn Lịch sử gửi của Thông báo")
            .WithTags("NotificationDeliveryHistory")
            .RequireAuthorization(RbacPolicies.NotificationRead);

        return endpoints;
    }

    /// <summary>
    /// Xử lý yêu cầu lấy danh sách Thông báo trong ứng dụng.
    /// </summary>
    /// <param name="user">Thông tin người dùng hiện tại.</param>
    /// <param name="useCase">Use case lấy danh sách Thông báo trong ứng dụng.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <param name="unreadOnly">Chỉ lấy Thông báo chưa đọc.</param>
    /// <param name="page">Số trang.</param>
    /// <param name="pageSize">Kích thước trang.</param>
    /// <returns>Kết quả HTTP của truy vấn danh sách.</returns>
    private static async Task<IResult> HandleGetInAppNotificationsAsync(
        ClaimsPrincipal user,
        InAppRecipientResolver recipientResolver,
        GetInAppNotificationsUseCase useCase,
        CancellationToken cancellationToken,
        bool unreadOnly = false,
        int page = DefaultPage,
        int pageSize = DefaultPageSize)
    {
        var access = await recipientResolver.ResolveExternalUserIdAsync(GetKeycloakSubject(user), cancellationToken);
        if (access.Status != AppStatus.Ok)
        {
            return ToHttpResult(access);
        }

        var query = new GetInAppNotificationsQuery(access.Value, unreadOnly, page, pageSize);
        var result = await useCase.HandleAsync(query, cancellationToken);
        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu lấy chi tiết Thông báo trong ứng dụng.
    /// </summary>
    /// <param name="id">Mã định danh Thông báo trong ứng dụng.</param>
    /// <param name="user">Thông tin người dùng hiện tại.</param>
    /// <param name="useCase">Use case lấy chi tiết Thông báo trong ứng dụng.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP của truy vấn chi tiết.</returns>
    private static async Task<IResult> HandleGetInAppNotificationByIdAsync(
        Guid id,
        ClaimsPrincipal user,
        InAppRecipientResolver recipientResolver,
        GetInAppNotificationByIdUseCase useCase,
        CancellationToken cancellationToken)
    {
        var access = await recipientResolver.ResolveExternalUserIdAsync(GetKeycloakSubject(user), cancellationToken);
        if (access.Status != AppStatus.Ok)
        {
            return ToHttpResult(access);
        }

        var query = new GetInAppNotificationByIdQuery(id, access.Value);
        var result = await useCase.HandleAsync(query, cancellationToken);
        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu lấy số lượng Thông báo trong ứng dụng chưa đọc.
    /// </summary>
    /// <param name="user">Thông tin người dùng hiện tại.</param>
    /// <param name="useCase">Use case lấy số lượng chưa đọc.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP của truy vấn số lượng chưa đọc.</returns>
    private static async Task<IResult> HandleGetUnreadCountAsync(
        ClaimsPrincipal user,
        InAppRecipientResolver recipientResolver,
        GetUnreadInAppNotificationCountUseCase useCase,
        CancellationToken cancellationToken)
    {
        var access = await recipientResolver.ResolveExternalUserIdAsync(GetKeycloakSubject(user), cancellationToken);
        if (access.Status != AppStatus.Ok)
        {
            return ToHttpResult(access);
        }

        var query = new GetUnreadInAppNotificationCountQuery(access.Value);
        var result = await useCase.HandleAsync(query, cancellationToken);
        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu đánh dấu Thông báo trong ứng dụng là đã đọc.
    /// </summary>
    /// <param name="id">Mã định danh Thông báo trong ứng dụng.</param>
    /// <param name="user">Thông tin người dùng hiện tại.</param>
    /// <param name="useCase">Use case đánh dấu đã đọc.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP của thao tác đánh dấu đã đọc.</returns>
    private static async Task<IResult> HandleMarkInAppNotificationAsReadAsync(
        Guid id,
        ClaimsPrincipal user,
        InAppRecipientResolver recipientResolver,
        MarkInAppNotificationAsReadUseCase useCase,
        CancellationToken cancellationToken)
    {
        var access = await recipientResolver.ResolveExternalUserIdAsync(GetKeycloakSubject(user), cancellationToken);
        if (access.Status != AppStatus.Ok)
        {
            return ToHttpResult(access);
        }

        var command = new MarkInAppNotificationAsReadCommand(id, access.Value);
        var result = await useCase.HandleAsync(command, cancellationToken);
        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu lấy lịch sử gửi Thông báo.
    /// </summary>
    /// <param name="notificationId">Mã định danh Thông báo.</param>
    /// <param name="useCase">Use case lấy lịch sử gửi Thông báo.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <param name="channel">Kênh gửi cần lọc.</param>
    /// <param name="result">Kết quả cần lọc.</param>
    /// <param name="page">Số trang.</param>
    /// <param name="pageSize">Kích thước trang.</param>
    /// <returns>Kết quả HTTP của truy vấn lịch sử gửi.</returns>
    private static async Task<IResult> HandleGetNotificationDeliveryHistoryAsync(
        Guid notificationId,
        GetNotificationDeliveryHistoryUseCase useCase,
        CancellationToken cancellationToken,
        string? channel = null,
        string? result = null,
        int page = DefaultPage,
        int pageSize = DefaultPageSize)
    {
        var query = new GetNotificationDeliveryHistoryQuery(notificationId, channel, result, page, pageSize);
        var resultData = await useCase.HandleAsync(query, cancellationToken);
        return ToHttpResult(resultData);
    }

    /// <summary>
    /// Lấy Định danh chủ thể Keycloak (claim <c>sub</c>) của EndUser hiện tại từ claims.
    /// </summary>
    /// <param name="user">Thông tin người dùng hiện tại.</param>
    /// <returns>Định danh chủ thể Keycloak nếu có; ngược lại null.</returns>
    private static string? GetKeycloakSubject(ClaimsPrincipal user)
    {
        return user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? user.FindFirstValue("sub");
    }
}
