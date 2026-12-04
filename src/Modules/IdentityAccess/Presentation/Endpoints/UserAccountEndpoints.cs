using BuildingBlocks.SharedKernel.Auditing;
using IdentityAccess.Application.IntegrationClientCredentials;
using IdentityAccess.Application.UserAccounts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using System.Security.Claims;
using static IdentityAccess.Presentation.IdentityAccessEndpointHelpers;

using static BuildingBlocks.SharedKernel.Api.AppResultHttpMapper;
namespace IdentityAccess.Presentation;

/// <summary>
/// Ánh xạ endpoint quản trị Tài khoản người dùng và Thông tin xác thực IntegrationClient.
/// </summary>
internal static class UserAccountEndpoints
{
    /// <summary>
    /// Đăng ký các endpoint Tài khoản người dùng vào nhóm route.
    /// </summary>
    /// <param name="group">Nhóm route đã cấu hình bảo vệ.</param>
    /// <returns>Nhóm route để chuỗi cấu hình.</returns>
    internal static RouteGroupBuilder MapUserAccountEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/", HandleGetUserAccountsAsync)
            .WithName("GetUserAccounts").WithSummary("Truy vấn danh sách Tài khoản người dùng");
        group.MapGet("/{id:guid}", HandleGetUserAccountByIdAsync)
            .WithName("GetUserAccountById").WithSummary("Lấy chi tiết Tài khoản người dùng");
        group.MapPost("/", HandleCreateUserAccountAsync)
            .WithName("CreateUserAccount").WithSummary("Tạo Tài khoản người dùng");
        group.MapPut("/{id:guid}", HandleUpdateUserAccountAsync)
            .WithName("UpdateUserAccount").WithSummary("Cập nhật Tài khoản người dùng");
        group.MapPost("/{id:guid}/lock", HandleLockUserAccountAsync)
            .WithName("LockUserAccount").WithSummary("Khóa Tài khoản người dùng");
        group.MapPost("/{id:guid}/unlock", HandleUnlockUserAccountAsync)
            .WithName("UnlockUserAccount").WithSummary("Mở khóa Tài khoản người dùng");
        group.MapDelete("/{id:guid}", HandleDeleteUserAccountAsync)
            .WithName("DeleteUserAccount").WithSummary("Xóa Tài khoản người dùng");
        group.MapGet("/{id:guid}/credentials", HandleGetCredentialsAsync)
            .WithName("GetIntegrationClientCredentials").WithSummary("Truy vấn Thông tin xác thực IntegrationClient");
        group.MapPost("/{id:guid}/credentials", HandleCreateCredentialAsync)
            .WithName("CreateIntegrationClientCredential").WithSummary("Tạo Thông tin xác thực IntegrationClient");
        group.MapPost("/{id:guid}/credentials/{credentialId:guid}/rotate", HandleRotateCredentialAsync)
            .WithName("RotateIntegrationClientCredential").WithSummary("Xoay vòng Thông tin xác thực IntegrationClient");
        group.MapPost("/{id:guid}/credentials/{credentialId:guid}/revoke", HandleRevokeCredentialAsync)
            .WithName("RevokeIntegrationClientCredential").WithSummary("Thu hồi Thông tin xác thực IntegrationClient");
        return group;
    }

    private static async Task<IResult> HandleGetUserAccountsAsync(
        GetUserAccountsUseCase useCase,
        CancellationToken cancellationToken,
        string? status = null,
        string? role = null,
        int page = 1,
        int pageSize = 20)
    {
        var result = await useCase.HandleAsync(new GetUserAccountsAppRequest(status, role, page, pageSize), cancellationToken);
        return ToHttpResult(result);
    }

    private static async Task<IResult> HandleGetUserAccountByIdAsync(
        Guid id,
        GetUserAccountByIdUseCase useCase,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(id, cancellationToken);
        return ToHttpResult(result);
    }

    private static async Task<IResult> HandleCreateUserAccountAsync(
        CreateUserAccountRequest? request,
        ClaimsPrincipal user,
        CreateUserAccountUseCase useCase,
        IAuditLogRecorder auditLogRecorder,
        CancellationToken cancellationToken)
    {
        var appRequest = request is null
            ? null
            : new CreateUserAccountAppRequest(request.UserName, request.Email, request.DisplayName, request.Role, request.Password);
        var result = await useCase.HandleAsync(appRequest, cancellationToken);
        await AuditOnSuccessAsync(result, auditLogRecorder, user, "CreateUserAccount", "UserAccount", value => value.Id.ToString(), cancellationToken);
        return ToHttpResult(result, value => $"/api/admin/users/{value.Id}");
    }

    private static async Task<IResult> HandleUpdateUserAccountAsync(
        Guid id,
        UpdateUserAccountRequest? request,
        ClaimsPrincipal user,
        UpdateUserAccountUseCase useCase,
        IAuditLogRecorder auditLogRecorder,
        CancellationToken cancellationToken)
    {
        var appRequest = request is null
            ? null
            : new UpdateUserAccountAppRequest(request.UserName, request.Email, request.DisplayName, request.Role, request.Password);
        var result = await useCase.HandleAsync(id, appRequest, cancellationToken);
        await AuditOnSuccessAsync(result, auditLogRecorder, user, "UpdateUserAccount", "UserAccount", id.ToString(), cancellationToken);
        return ToHttpResult(result);
    }

    private static async Task<IResult> HandleLockUserAccountAsync(
        Guid id,
        ClaimsPrincipal user,
        LockUserAccountUseCase useCase,
        IAuditLogRecorder auditLogRecorder,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(id, CreateCallerContext(user), cancellationToken);
        await AuditOnSuccessAsync(result, auditLogRecorder, user, "LockUserAccount", "UserAccount", id.ToString(), cancellationToken);
        return ToHttpResult(result);
    }

    private static async Task<IResult> HandleUnlockUserAccountAsync(
        Guid id,
        ClaimsPrincipal user,
        UnlockUserAccountUseCase useCase,
        IAuditLogRecorder auditLogRecorder,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(id, cancellationToken);
        await AuditOnSuccessAsync(result, auditLogRecorder, user, "UnlockUserAccount", "UserAccount", id.ToString(), cancellationToken);
        return ToHttpResult(result);
    }

    private static async Task<IResult> HandleDeleteUserAccountAsync(
        Guid id,
        ClaimsPrincipal user,
        DeleteUserAccountUseCase useCase,
        IAuditLogRecorder auditLogRecorder,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(id, CreateCallerContext(user), cancellationToken);
        await AuditOnSuccessAsync(result, auditLogRecorder, user, "DeleteUserAccount", "UserAccount", id.ToString(), cancellationToken);
        return ToHttpResult(result);
    }

    private static async Task<IResult> HandleGetCredentialsAsync(
        Guid id,
        GetIntegrationClientCredentialsUseCase useCase,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(id, cancellationToken);
        return ToHttpResult(result);
    }

    private static async Task<IResult> HandleCreateCredentialAsync(
        Guid id,
        CreateIntegrationClientCredentialRequest? request,
        ClaimsPrincipal user,
        CreateIntegrationClientCredentialUseCase useCase,
        IAuditLogRecorder auditLogRecorder,
        CancellationToken cancellationToken)
    {
        var appRequest = request is null
            ? new CreateIntegrationClientCredentialAppRequest(null, null)
            : new CreateIntegrationClientCredentialAppRequest(request.ClientId, request.ExpiresAtUtc);
        var result = await useCase.HandleAsync(id, appRequest, cancellationToken);
        await AuditOnSuccessAsync(result, auditLogRecorder, user, "CreateIntegrationClientCredential", "IntegrationClientCredential", value => value.Credential.Id.ToString(), cancellationToken);
        return ToHttpResult(result, value => $"/api/admin/users/{id}/credentials/{value.Credential.Id}");
    }

    private static async Task<IResult> HandleRotateCredentialAsync(
        Guid id,
        Guid credentialId,
        ClaimsPrincipal user,
        RotateIntegrationClientCredentialUseCase useCase,
        IAuditLogRecorder auditLogRecorder,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(id, credentialId, cancellationToken);
        await AuditOnSuccessAsync(result, auditLogRecorder, user, "RotateIntegrationClientCredential", "IntegrationClientCredential", credentialId.ToString(), cancellationToken);
        return ToHttpResult(result);
    }

    private static async Task<IResult> HandleRevokeCredentialAsync(
        Guid id,
        Guid credentialId,
        ClaimsPrincipal user,
        RevokeIntegrationClientCredentialUseCase useCase,
        IAuditLogRecorder auditLogRecorder,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(id, credentialId, cancellationToken);
        await AuditOnSuccessAsync(result, auditLogRecorder, user, "RevokeIntegrationClientCredential", "IntegrationClientCredential", credentialId.ToString(), cancellationToken);
        return ToHttpResult(result);
    }
}
