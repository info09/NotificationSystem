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
        group.MapGet("/", HandleGetEndUserProfilesAsync);
        group.MapGet("/by-external-id/{externalUserId}", HandleGetEndUserProfileByExternalUserIdAsync);
        group.MapGet("/{id:guid}", HandleGetEndUserProfileByIdAsync);
        group.MapPost("/", HandleCreateEndUserProfileAsync);
        group.MapPut("/{id:guid}", HandleUpdateEndUserProfileAsync);
        group.MapPost("/{id:guid}/lock", HandleLockEndUserProfileAsync);
        group.MapPost("/{id:guid}/unlock", HandleUnlockEndUserProfileAsync);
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
            : new CreateEndUserProfileAppRequest(request.ExternalUserId, request.DisplayName, request.Email, request.PhoneNumber);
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
            : new UpdateEndUserProfileAppRequest(request.DisplayName, request.Email, request.PhoneNumber);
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
