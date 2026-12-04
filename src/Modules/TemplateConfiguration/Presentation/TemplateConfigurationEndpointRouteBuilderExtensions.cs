using System.Security.Claims;
using BuildingBlocks.SharedKernel.Api;
using BuildingBlocks.SharedKernel.Auditing;
using BuildingBlocks.SharedKernel.Constants;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using TemplateConfiguration.Application;
using TemplateConfiguration.Application.IntegrationEventRoutes;
using TemplateConfiguration.Application.NotificationChannelConfigs;
using TemplateConfiguration.Application.NotificationTemplates;
using BuildingBlocks.SharedKernel.Application;

using static BuildingBlocks.SharedKernel.Api.AppResultHttpMapper;
namespace TemplateConfiguration.Presentation;

/// <summary>
/// Phương thức mở rộng ánh xạ endpoint cho module TemplateConfiguration.
/// </summary>
public static class TemplateConfigurationEndpointRouteBuilderExtensions
{
    /// <summary>
    /// Đăng ký các endpoint TemplateConfiguration vào route builder.
    /// </summary>
    /// <param name="endpoints">Route builder của ứng dụng.</param>
    /// <returns>Route builder để chuỗi cấu hình.</returns>
    public static IEndpointRouteBuilder MapTemplateConfigurationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var group = endpoints.MapGroup("/api/admin/notification-templates")
            .WithTags("TemplateConfiguration")
            .RequireAuthorization(RbacPolicies.SystemAdministrator);

        group.MapGet("/", HandleGetNotificationTemplatesAsync)
            .WithName("GetNotificationTemplates").WithSummary("Truy vấn danh sách Mẫu thông báo");
        group.MapGet("/{id:guid}", HandleGetNotificationTemplateByIdAsync)
            .WithName("GetNotificationTemplateById").WithSummary("Lấy chi tiết Mẫu thông báo");
        group.MapPost("/", HandleCreateNotificationTemplateAsync)
            .WithName("CreateNotificationTemplate").WithSummary("Tạo Mẫu thông báo");
        group.MapPut("/{id:guid}", HandleUpdateNotificationTemplateAsync)
            .WithName("UpdateNotificationTemplate").WithSummary("Cập nhật Mẫu thông báo");
        group.MapDelete("/{id:guid}", HandleDeleteNotificationTemplateAsync)
            .WithName("DeleteNotificationTemplate").WithSummary("Xóa Mẫu thông báo");

        var channelConfigGroup = endpoints.MapGroup("/api/admin/notification-channel-configs")
            .WithTags("TemplateConfiguration")
            .RequireAuthorization(RbacPolicies.SystemAdministrator);

        channelConfigGroup.MapGet("/", HandleGetNotificationChannelConfigsAsync)
            .WithName("GetNotificationChannelConfigs").WithSummary("Truy vấn danh sách Cấu hình kênh thông báo");
        channelConfigGroup.MapGet("/{id:guid}", HandleGetNotificationChannelConfigByIdAsync)
            .WithName("GetNotificationChannelConfigById").WithSummary("Lấy chi tiết Cấu hình kênh thông báo");
        channelConfigGroup.MapPost("/", HandleCreateNotificationChannelConfigAsync)
            .WithName("CreateNotificationChannelConfig").WithSummary("Tạo Cấu hình kênh thông báo");
        channelConfigGroup.MapPut("/{id:guid}", HandleUpdateNotificationChannelConfigAsync)
            .WithName("UpdateNotificationChannelConfig").WithSummary("Cập nhật Cấu hình kênh thông báo");
        channelConfigGroup.MapDelete("/{id:guid}", HandleDeleteNotificationChannelConfigAsync)
            .WithName("DeleteNotificationChannelConfig").WithSummary("Xóa Cấu hình kênh thông báo");

        var integrationEventRouteGroup = endpoints.MapGroup("/api/admin/integration-event-routes")
            .WithTags("TemplateConfiguration")
            .RequireAuthorization(RbacPolicies.SystemAdministrator);

        integrationEventRouteGroup.MapGet("/", HandleGetIntegrationEventRoutesAsync)
            .WithName("GetIntegrationEventRoutes").WithSummary("Truy vấn danh sách Định tuyến sự kiện tích hợp");
        integrationEventRouteGroup.MapGet("/{id:guid}", HandleGetIntegrationEventRouteByIdAsync)
            .WithName("GetIntegrationEventRouteById").WithSummary("Lấy chi tiết Định tuyến sự kiện tích hợp");
        integrationEventRouteGroup.MapPost("/", HandleCreateIntegrationEventRouteAsync)
            .WithName("CreateIntegrationEventRoute").WithSummary("Tạo Định tuyến sự kiện tích hợp");
        integrationEventRouteGroup.MapPut("/{id:guid}", HandleUpdateIntegrationEventRouteAsync)
            .WithName("UpdateIntegrationEventRoute").WithSummary("Cập nhật Định tuyến sự kiện tích hợp");
        integrationEventRouteGroup.MapDelete("/{id:guid}", HandleDeleteIntegrationEventRouteAsync)
            .WithName("DeleteIntegrationEventRoute").WithSummary("Xóa Định tuyến sự kiện tích hợp");

        return endpoints;
    }

    /// <summary>
    /// Xử lý yêu cầu truy vấn danh sách Mẫu thông báo.
    /// </summary>
    /// <param name="useCase">Use case truy vấn danh sách.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <param name="channel">Kênh lọc.</param>
    /// <param name="isActive">Trạng thái kích hoạt lọc.</param>
    /// <param name="keyword">Từ khóa tìm kiếm.</param>
    /// <param name="page">Số trang.</param>
    /// <param name="pageSize">Kích thước trang.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleGetNotificationTemplatesAsync(
        GetNotificationTemplatesUseCase useCase,
        CancellationToken cancellationToken,
        string? channel = null,
        bool? isActive = null,
        string? keyword = null,
        int page = 1,
        int pageSize = 20)
    {
        var result = await useCase.HandleAsync(
            new GetNotificationTemplatesAppRequest(channel, isActive, keyword, page, pageSize),
            cancellationToken);
        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu lấy chi tiết Mẫu thông báo.
    /// </summary>
    /// <param name="id">Mã định danh mẫu.</param>
    /// <param name="useCase">Use case lấy chi tiết.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleGetNotificationTemplateByIdAsync(
        Guid id,
        GetNotificationTemplateByIdUseCase useCase,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(id, cancellationToken);
        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu tạo Mẫu thông báo.
    /// </summary>
    /// <param name="request">Yêu cầu tạo mẫu.</param>
    /// <param name="useCase">Use case tạo mẫu.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleCreateNotificationTemplateAsync(
        CreateNotificationTemplateRequest? request,
        CreateNotificationTemplateUseCase useCase,
        IAuditLogRecorder auditLogRecorder,
        ClaimsPrincipal user,
        CancellationToken cancellationToken)
    {
        var appRequest = request is null
            ? null
            : new CreateNotificationTemplateAppRequest(
                request.TemplateKey,
                request.Name,
                request.Description,
                request.Channel,
                request.Subject,
                request.Body,
                request.IsActive);

        var result = await useCase.HandleAsync(appRequest, cancellationToken);
        if (result.Status is AppStatus.Ok or AppStatus.Created && result.Value is not null)
        {
            await RecordAuditAsync(auditLogRecorder, user, "CreateNotificationTemplate", "NotificationTemplate", result.Value.Id.ToString(), "Success", cancellationToken);
        }

        return ToHttpResult(result, value => $"/api/admin/notification-templates/{value.Id}");
    }

    /// <summary>
    /// Xử lý yêu cầu cập nhật Mẫu thông báo.
    /// </summary>
    /// <param name="id">Mã định danh mẫu.</param>
    /// <param name="request">Yêu cầu cập nhật.</param>
    /// <param name="useCase">Use case cập nhật mẫu.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleUpdateNotificationTemplateAsync(
        Guid id,
        UpdateNotificationTemplateRequest? request,
        UpdateNotificationTemplateUseCase useCase,
        IAuditLogRecorder auditLogRecorder,
        ClaimsPrincipal user,
        CancellationToken cancellationToken)
    {
        var appRequest = request is null
            ? null
            : new UpdateNotificationTemplateAppRequest(
                request.Name,
                request.Description,
                request.Channel,
                request.Subject,
                request.Body,
                request.IsActive);

        var result = await useCase.HandleAsync(id, appRequest, cancellationToken);
        if (result.Status is AppStatus.Ok or AppStatus.Created)
        {
            await RecordAuditAsync(auditLogRecorder, user, "UpdateNotificationTemplate", "NotificationTemplate", id.ToString(), "Success", cancellationToken);
        }

        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu xóa Mẫu thông báo.
    /// </summary>
    /// <param name="id">Mã định danh mẫu.</param>
    /// <param name="useCase">Use case xóa mẫu.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleDeleteNotificationTemplateAsync(
        Guid id,
        DeleteNotificationTemplateUseCase useCase,
        IAuditLogRecorder auditLogRecorder,
        ClaimsPrincipal user,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(id, cancellationToken);
        if (result.Status is AppStatus.Ok or AppStatus.Created)
        {
            await RecordAuditAsync(auditLogRecorder, user, "DeleteNotificationTemplate", "NotificationTemplate", id.ToString(), "Success", cancellationToken);
        }

        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu truy vấn danh sách Cấu hình kênh thông báo.
    /// </summary>
    /// <param name="useCase">Use case truy vấn danh sách.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <param name="channel">Kênh lọc.</param>
    /// <param name="isEnabled">Trạng thái bật/tắt lọc.</param>
    /// <param name="page">Số trang.</param>
    /// <param name="pageSize">Kích thước trang.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleGetNotificationChannelConfigsAsync(
        GetNotificationChannelConfigsUseCase useCase,
        CancellationToken cancellationToken,
        string? channel = null,
        bool? isEnabled = null,
        int page = 1,
        int pageSize = 20)
    {
        var result = await useCase.HandleAsync(
            new GetNotificationChannelConfigsAppRequest(channel, isEnabled, page, pageSize),
            cancellationToken);
        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu lấy chi tiết Cấu hình kênh thông báo.
    /// </summary>
    /// <param name="id">Mã định danh cấu hình.</param>
    /// <param name="useCase">Use case lấy chi tiết.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleGetNotificationChannelConfigByIdAsync(
        Guid id,
        GetNotificationChannelConfigByIdUseCase useCase,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(id, cancellationToken);
        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu tạo Cấu hình kênh thông báo.
    /// </summary>
    /// <param name="request">Yêu cầu tạo cấu hình.</param>
    /// <param name="useCase">Use case tạo cấu hình.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleCreateNotificationChannelConfigAsync(
        CreateNotificationChannelConfigRequest? request,
        CreateNotificationChannelConfigUseCase useCase,
        IAuditLogRecorder auditLogRecorder,
        ClaimsPrincipal user,
        CancellationToken cancellationToken)
    {
        var appRequest = request is null
            ? null
            : new CreateNotificationChannelConfigAppRequest(
                request.Channel,
                request.DisplayName,
                request.Description,
                request.IsEnabled);

        var result = await useCase.HandleAsync(appRequest, cancellationToken);
        if (result.Status is AppStatus.Ok or AppStatus.Created && result.Value is not null)
        {
            await RecordAuditAsync(auditLogRecorder, user, "CreateNotificationChannelConfig", "NotificationChannelConfig", result.Value.Id.ToString(), "Success", cancellationToken);
        }

        return ToHttpResult(result, value => $"/api/admin/notification-channel-configs/{value.Id}");
    }

    /// <summary>
    /// Xử lý yêu cầu cập nhật Cấu hình kênh thông báo.
    /// </summary>
    /// <param name="id">Mã định danh cấu hình.</param>
    /// <param name="request">Yêu cầu cập nhật.</param>
    /// <param name="useCase">Use case cập nhật cấu hình.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleUpdateNotificationChannelConfigAsync(
        Guid id,
        UpdateNotificationChannelConfigRequest? request,
        UpdateNotificationChannelConfigUseCase useCase,
        IAuditLogRecorder auditLogRecorder,
        ClaimsPrincipal user,
        CancellationToken cancellationToken)
    {
        var appRequest = request is null
            ? null
            : new UpdateNotificationChannelConfigAppRequest(
                request.DisplayName,
                request.Description,
                request.IsEnabled);

        var result = await useCase.HandleAsync(id, appRequest, cancellationToken);
        if (result.Status is AppStatus.Ok or AppStatus.Created)
        {
            await RecordAuditAsync(auditLogRecorder, user, "UpdateNotificationChannelConfig", "NotificationChannelConfig", id.ToString(), "Success", cancellationToken);
        }

        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu xóa Cấu hình kênh thông báo.
    /// </summary>
    /// <param name="id">Mã định danh cấu hình.</param>
    /// <param name="useCase">Use case xóa cấu hình.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleDeleteNotificationChannelConfigAsync(
        Guid id,
        DeleteNotificationChannelConfigUseCase useCase,
        IAuditLogRecorder auditLogRecorder,
        ClaimsPrincipal user,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(id, cancellationToken);
        if (result.Status is AppStatus.Ok or AppStatus.Created)
        {
            await RecordAuditAsync(auditLogRecorder, user, "DeleteNotificationChannelConfig", "NotificationChannelConfig", id.ToString(), "Success", cancellationToken);
        }

        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu truy vấn danh sách Định tuyến sự kiện tích hợp.
    /// </summary>
    /// <param name="useCase">Use case truy vấn danh sách.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <param name="eventType">Loại sự kiện lọc.</param>
    /// <param name="channel">Kênh lọc.</param>
    /// <param name="isActive">Trạng thái kích hoạt lọc.</param>
    /// <param name="page">Số trang.</param>
    /// <param name="pageSize">Kích thước trang.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleGetIntegrationEventRoutesAsync(
        GetIntegrationEventRoutesUseCase useCase,
        CancellationToken cancellationToken,
        string? eventType = null,
        string? channel = null,
        bool? isActive = null,
        int page = 1,
        int pageSize = 20)
    {
        var result = await useCase.HandleAsync(
            new GetIntegrationEventRoutesAppRequest(eventType, channel, isActive, page, pageSize),
            cancellationToken);
        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu lấy chi tiết Định tuyến sự kiện tích hợp.
    /// </summary>
    /// <param name="id">Mã định danh định tuyến.</param>
    /// <param name="useCase">Use case lấy chi tiết.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleGetIntegrationEventRouteByIdAsync(
        Guid id,
        GetIntegrationEventRouteByIdUseCase useCase,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(id, cancellationToken);
        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu tạo Định tuyến sự kiện tích hợp.
    /// </summary>
    /// <param name="request">Yêu cầu tạo định tuyến.</param>
    /// <param name="useCase">Use case tạo định tuyến.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleCreateIntegrationEventRouteAsync(
        CreateIntegrationEventRouteRequest? request,
        CreateIntegrationEventRouteUseCase useCase,
        IAuditLogRecorder auditLogRecorder,
        ClaimsPrincipal user,
        CancellationToken cancellationToken)
    {
        var appRequest = request is null
            ? null
            : new CreateIntegrationEventRouteAppRequest(
                request.EventType,
                request.NotificationTemplateId,
                request.Channel,
                request.Description,
                request.IsActive);

        var result = await useCase.HandleAsync(appRequest, cancellationToken);
        if (result.Status is AppStatus.Ok or AppStatus.Created && result.Value is not null)
        {
            await RecordAuditAsync(auditLogRecorder, user, "CreateIntegrationEventRoute", "IntegrationEventRoute", result.Value.Id.ToString(), "Success", cancellationToken);
        }

        return ToHttpResult(result, value => $"/api/admin/integration-event-routes/{value.Id}");
    }

    /// <summary>
    /// Xử lý yêu cầu cập nhật Định tuyến sự kiện tích hợp.
    /// </summary>
    /// <param name="id">Mã định danh định tuyến.</param>
    /// <param name="request">Yêu cầu cập nhật.</param>
    /// <param name="useCase">Use case cập nhật định tuyến.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleUpdateIntegrationEventRouteAsync(
        Guid id,
        UpdateIntegrationEventRouteRequest? request,
        UpdateIntegrationEventRouteUseCase useCase,
        IAuditLogRecorder auditLogRecorder,
        ClaimsPrincipal user,
        CancellationToken cancellationToken)
    {
        var appRequest = request is null
            ? null
            : new UpdateIntegrationEventRouteAppRequest(
                request.EventType,
                request.NotificationTemplateId,
                request.Channel,
                request.Description,
                request.IsActive);

        var result = await useCase.HandleAsync(id, appRequest, cancellationToken);
        if (result.Status is AppStatus.Ok or AppStatus.Created)
        {
            await RecordAuditAsync(auditLogRecorder, user, "UpdateIntegrationEventRoute", "IntegrationEventRoute", id.ToString(), "Success", cancellationToken);
        }

        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu xóa Định tuyến sự kiện tích hợp.
    /// </summary>
    /// <param name="id">Mã định danh định tuyến.</param>
    /// <param name="useCase">Use case xóa định tuyến.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleDeleteIntegrationEventRouteAsync(
        Guid id,
        DeleteIntegrationEventRouteUseCase useCase,
        IAuditLogRecorder auditLogRecorder,
        ClaimsPrincipal user,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(id, cancellationToken);
        if (result.Status is AppStatus.Ok or AppStatus.Created)
        {
            await RecordAuditAsync(auditLogRecorder, user, "DeleteIntegrationEventRoute", "IntegrationEventRoute", id.ToString(), "Success", cancellationToken);
        }

        return ToHttpResult(result);
    }

    private static async Task RecordAuditAsync(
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

        await auditLogRecorder.RecordAsync(
            new AuditLogEntry(actorUserId, actorRole, action, targetType, targetId, result),
            cancellationToken);
    }
}

/// <summary>
/// Yêu cầu tạo Mẫu thông báo.
/// </summary>
/// <param name="TemplateKey">Khóa định danh nghiệp vụ.</param>
/// <param name="Name">Tên hiển thị.</param>
/// <param name="Description">Mô tả.</param>
/// <param name="Channel">Kênh thông báo.</param>
/// <param name="Subject">Tiêu đề.</param>
/// <param name="Body">Nội dung mẫu.</param>
/// <param name="IsActive">Trạng thái kích hoạt.</param>
public sealed record CreateNotificationTemplateRequest(
    string? TemplateKey,
    string? Name,
    string? Description,
    string? Channel,
    string? Subject,
    string? Body,
    bool? IsActive);

/// <summary>
/// Yêu cầu cập nhật Mẫu thông báo.
/// </summary>
/// <param name="Name">Tên hiển thị.</param>
/// <param name="Description">Mô tả.</param>
/// <param name="Channel">Kênh thông báo.</param>
/// <param name="Subject">Tiêu đề.</param>
/// <param name="Body">Nội dung mẫu.</param>
/// <param name="IsActive">Trạng thái kích hoạt.</param>
public sealed record UpdateNotificationTemplateRequest(
    string? Name,
    string? Description,
    string? Channel,
    string? Subject,
    string? Body,
    bool? IsActive);

/// <summary>
/// Yêu cầu tạo Cấu hình kênh thông báo.
/// </summary>
/// <param name="Channel">Kênh thông báo.</param>
/// <param name="DisplayName">Tên hiển thị.</param>
/// <param name="Description">Mô tả.</param>
/// <param name="IsEnabled">Trạng thái bật/tắt.</param>
public sealed record CreateNotificationChannelConfigRequest(
    string? Channel,
    string? DisplayName,
    string? Description,
    bool? IsEnabled);

/// <summary>
/// Yêu cầu cập nhật Cấu hình kênh thông báo.
/// </summary>
/// <param name="DisplayName">Tên hiển thị.</param>
/// <param name="Description">Mô tả.</param>
/// <param name="IsEnabled">Trạng thái bật/tắt.</param>
public sealed record UpdateNotificationChannelConfigRequest(
    string? DisplayName,
    string? Description,
    bool? IsEnabled);

/// <summary>
/// Yêu cầu tạo Định tuyến sự kiện tích hợp.
/// </summary>
/// <param name="EventType">Loại sự kiện tích hợp.</param>
/// <param name="NotificationTemplateId">Mã định danh Mẫu thông báo.</param>
/// <param name="Channel">Kênh thông báo.</param>
/// <param name="Description">Mô tả.</param>
/// <param name="IsActive">Trạng thái kích hoạt.</param>
public sealed record CreateIntegrationEventRouteRequest(
    string? EventType,
    Guid? NotificationTemplateId,
    string? Channel,
    string? Description,
    bool? IsActive);

/// <summary>
/// Yêu cầu cập nhật Định tuyến sự kiện tích hợp.
/// </summary>
/// <param name="EventType">Loại sự kiện tích hợp.</param>
/// <param name="NotificationTemplateId">Mã định danh Mẫu thông báo.</param>
/// <param name="Channel">Kênh thông báo.</param>
/// <param name="Description">Mô tả.</param>
/// <param name="IsActive">Trạng thái kích hoạt.</param>
public sealed record UpdateIntegrationEventRouteRequest(
    string? EventType,
    Guid? NotificationTemplateId,
    string? Channel,
    string? Description,
    bool? IsActive);
