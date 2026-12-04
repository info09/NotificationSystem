using IdentityAccess.Application.EndUserProfiles;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using static IdentityAccess.Presentation.IdentityAccessEndpointHelpers;

using static BuildingBlocks.SharedKernel.Api.AppResultHttpMapper;
namespace IdentityAccess.Presentation;

/// <summary>
/// Ánh xạ endpoint quản trị Hồ sơ người nhận EndUser.
/// </summary>
internal static class EndUserProfileEndpoints
{
    /// <summary>
    /// Đăng ký các endpoint Hồ sơ người nhận EndUser vào nhóm route.
    /// </summary>
    /// <param name="group">Nhóm route đã cấu hình bảo vệ.</param>
    /// <returns>Nhóm route để chuỗi cấu hình.</returns>
    internal static RouteGroupBuilder MapEndUserProfileEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/", HandleGetEndUserProfilesAsync)
            .WithName("GetEndUserProfiles").WithSummary("Truy vấn danh sách Hồ sơ người nhận EndUser");
        group.MapGet("/by-external-id/{externalUserId}", HandleGetEndUserProfileByExternalUserIdAsync)
            .WithName("GetEndUserProfileByExternalUserId").WithSummary("Lấy Hồ sơ người nhận EndUser theo mã định danh ngoài");
        group.MapGet("/{id:guid}", HandleGetEndUserProfileByIdAsync)
            .WithName("GetEndUserProfileById").WithSummary("Lấy chi tiết Hồ sơ người nhận EndUser");
        group.MapPost("/", HandleCreateEndUserProfileAsync)
            .WithName("CreateEndUserProfile").WithSummary("Tạo Hồ sơ người nhận EndUser");
        group.MapPut("/{id:guid}", HandleUpdateEndUserProfileAsync)
            .WithName("UpdateEndUserProfile").WithSummary("Cập nhật Hồ sơ người nhận EndUser");
        group.MapPost("/{id:guid}/lock", HandleLockEndUserProfileAsync)
            .WithName("LockEndUserProfile").WithSummary("Khóa Hồ sơ người nhận EndUser");
        group.MapPost("/{id:guid}/unlock", HandleUnlockEndUserProfileAsync)
            .WithName("UnlockEndUserProfile").WithSummary("Mở khóa Hồ sơ người nhận EndUser");
        return group;
    }

    private static async Task<IResult> HandleGetEndUserProfilesAsync(
        GetEndUserProfilesUseCase useCase,
        CancellationToken cancellationToken,
        string? status = null,
        string? externalUserId = null,
        int page = 1,
        int pageSize = 20)
    {
        var result = await useCase.HandleAsync(
            new GetEndUserProfilesAppRequest(status, externalUserId, page, pageSize),
            cancellationToken);
        return ToHttpResult(result);
    }

    private static async Task<IResult> HandleGetEndUserProfileByIdAsync(
        Guid id,
        GetEndUserProfileByIdUseCase useCase,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(id, cancellationToken);
        return ToHttpResult(result);
    }

    private static async Task<IResult> HandleGetEndUserProfileByExternalUserIdAsync(
        string externalUserId,
        GetEndUserProfileByExternalUserIdUseCase useCase,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(externalUserId, cancellationToken);
        return ToHttpResult(result);
    }

    private static async Task<IResult> HandleCreateEndUserProfileAsync(
        CreateEndUserProfileRequest? request,
        CreateEndUserProfileUseCase useCase,
        CancellationToken cancellationToken)
    {
        var appRequest = request is null
            ? null
            : new CreateEndUserProfileAppRequest(request.ExternalUserId, request.DisplayName, request.Email, request.PhoneNumber, request.KeycloakSubject);
        var result = await useCase.HandleAsync(appRequest, cancellationToken);
        return ToHttpResult(result, value => $"/api/admin/end-user-profiles/{value.Id}");
    }

    private static async Task<IResult> HandleUpdateEndUserProfileAsync(
        Guid id,
        UpdateEndUserProfileRequest? request,
        UpdateEndUserProfileUseCase useCase,
        CancellationToken cancellationToken)
    {
        var appRequest = request is null
            ? null
            : new UpdateEndUserProfileAppRequest(request.DisplayName, request.Email, request.PhoneNumber, request.KeycloakSubject);
        var result = await useCase.HandleAsync(id, appRequest, cancellationToken);
        return ToHttpResult(result);
    }

    private static async Task<IResult> HandleLockEndUserProfileAsync(
        Guid id,
        LockEndUserProfileUseCase useCase,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(id, cancellationToken);
        return ToHttpResult(result);
    }

    private static async Task<IResult> HandleUnlockEndUserProfileAsync(
        Guid id,
        UnlockEndUserProfileUseCase useCase,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(id, cancellationToken);
        return ToHttpResult(result);
    }
}
