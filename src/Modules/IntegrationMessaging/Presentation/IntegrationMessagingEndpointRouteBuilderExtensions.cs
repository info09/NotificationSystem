using System.Text.Json;
using BuildingBlocks.SharedKernel.Api;
using BuildingBlocks.SharedKernel.Constants;
using IntegrationMessaging.Application;
using IntegrationMessaging.Application.IntegrationEvents;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using BuildingBlocks.SharedKernel.Application;

using static BuildingBlocks.SharedKernel.Api.AppResultHttpMapper;
namespace IntegrationMessaging.Presentation;

/// <summary>
/// Phương thức mở rộng ánh xạ endpoint cho module IntegrationMessaging.
/// </summary>
public static class IntegrationMessagingEndpointRouteBuilderExtensions
{
    /// <summary>
    /// Đăng ký các endpoint IntegrationMessaging vào route builder.
    /// </summary>
    /// <param name="endpoints">Route builder của ứng dụng.</param>
    /// <returns>Route builder để chuỗi cấu hình.</returns>
    public static IEndpointRouteBuilder MapIntegrationMessagingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints.MapPost("/api/integration-events", HandleReceiveIntegrationEventAsync)
            .WithName("ReceiveIntegrationEvent")
            .WithSummary("Tiếp nhận Sự kiện tích hợp")
            .WithDescription("Nhận envelope Sự kiện tích hợp từ hệ thống nguồn (idempotent theo IdempotencyKey). Chỉ IntegrationClient được phép.")
            .WithTags("IntegrationMessaging")
            .RequireAuthorization(RbacPolicies.IntegrationClient)
            .RequireRateLimiting("ingest");

        return endpoints;
    }

    /// <summary>
    /// Xử lý yêu cầu tiếp nhận Sự kiện tích hợp.
    /// </summary>
    /// <param name="request">Yêu cầu tiếp nhận Sự kiện tích hợp.</param>
    /// <param name="useCase">Use case tiếp nhận Sự kiện tích hợp.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleReceiveIntegrationEventAsync(
        ReceiveIntegrationEventRequest? request,
        ReceiveIntegrationEventUseCase useCase,
        CancellationToken cancellationToken)
    {
        var appRequest = request is null
            ? null
            : new ReceiveIntegrationEventAppRequest(
                request.MessageId,
                request.EventId,
                request.EventType,
                request.OccurredAt,
                request.Source,
                request.IdempotencyKey,
                request.Version,
                request.Payload);

        var result = await useCase.HandleAsync(appRequest, cancellationToken);
        return ToHttpResult(result, value => $"/api/integration-events/{value.Id}");
    }
}

/// <summary>
/// Yêu cầu tiếp nhận Sự kiện tích hợp.
/// </summary>
/// <param name="MessageId">Mã định danh Thông điệp.</param>
/// <param name="EventId">Mã định danh Sự kiện tích hợp.</param>
/// <param name="EventType">Loại Sự kiện tích hợp.</param>
/// <param name="OccurredAt">Thời điểm phát sinh sự kiện.</param>
/// <param name="Source">Hệ thống nguồn.</param>
/// <param name="IdempotencyKey">Khóa chống trùng.</param>
/// <param name="Version">Phiên bản envelope.</param>
/// <param name="Payload">Nội dung payload.</param>
public sealed record ReceiveIntegrationEventRequest(
    Guid? MessageId,
    Guid? EventId,
    string? EventType,
    DateTime? OccurredAt,
    string? Source,
    string? IdempotencyKey,
    string? Version,
    JsonElement? Payload);
