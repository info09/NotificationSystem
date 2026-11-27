using BuildingBlocks.SharedKernel.Api;
using BuildingBlocks.SharedKernel.Auditing;
using BuildingBlocks.SharedKernel.Constants;
using IdentityAccess.Application;
using IdentityAccess.Application.EndUserProfiles;
using IdentityAccess.Application.UserAccounts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using System.Security.Claims;

namespace IdentityAccess.Presentation;

/// <summary>
/// Phương thức mở rộng ánh xạ endpoint cho module IdentityAccess.
/// </summary>
public static class IdentityAccessEndpointRouteBuilderExtensions
{
    /// <summary>
    /// Đăng ký các endpoint IdentityAccess vào route builder.
    /// </summary>
    /// <param name="endpoints">Route builder của ứng dụng.</param>
    /// <returns>Route builder để chuỗi cấu hình.</returns>
    public static IEndpointRouteBuilder MapIdentityAccessEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var group = endpoints.MapGroup("/api/admin/users")
            .WithTags("IdentityAccess")
            .RequireAuthorization(RbacPolicies.SystemAdministrator);

        group.MapGet("/", HandleGetUserAccountsAsync);
        group.MapGet("/{id:guid}", HandleGetUserAccountByIdAsync);
        group.MapPost("/", HandleCreateUserAccountAsync);
        group.MapPut("/{id:guid}", HandleUpdateUserAccountAsync);
        group.MapPost("/{id:guid}/lock", HandleLockUserAccountAsync);
        group.MapPost("/{id:guid}/unlock", HandleUnlockUserAccountAsync);
        group.MapDelete("/{id:guid}", HandleDeleteUserAccountAsync);
        group.MapGet("/{id:guid}/credentials", HandleGetCredentialsAsync);
        group.MapPost("/{id:guid}/credentials", HandleCreateCredentialAsync);
        group.MapPost("/{id:guid}/credentials/{credentialId:guid}/rotate", HandleRotateCredentialAsync);
        group.MapPost("/{id:guid}/credentials/{credentialId:guid}/revoke", HandleRevokeCredentialAsync);

        var endUserProfilesGroup = endpoints.MapGroup("/api/admin/end-user-profiles")
            .WithTags("IdentityAccess")
            .RequireAuthorization(RbacPolicies.SystemAdministrator);

        endUserProfilesGroup.MapGet("/", HandleGetEndUserProfilesAsync);
        endUserProfilesGroup.MapGet("/by-external-id/{externalUserId}", HandleGetEndUserProfileByExternalUserIdAsync);
        endUserProfilesGroup.MapGet("/{id:guid}", HandleGetEndUserProfileByIdAsync);
        endUserProfilesGroup.MapPost("/", HandleCreateEndUserProfileAsync);
        endUserProfilesGroup.MapPut("/{id:guid}", HandleUpdateEndUserProfileAsync);
        endUserProfilesGroup.MapPost("/{id:guid}/lock", HandleLockEndUserProfileAsync);
        endUserProfilesGroup.MapPost("/{id:guid}/unlock", HandleUnlockEndUserProfileAsync);

        endpoints.MapPost("/api/auth/client-credentials/token", HandleIssueClientCredentialsTokenAsync)
            .WithTags("IdentityAccess")
            .AllowAnonymous()
            .RequireRateLimiting("auth-strict");

        endpoints.MapPost("/api/auth/login", HandleLoginAsync)
            .WithTags("IdentityAccess")
            .AllowAnonymous()
            .RequireRateLimiting("auth-strict");

        endpoints.MapPost("/api/auth/password-reset/request", HandleRequestPasswordResetAsync)
            .WithTags("IdentityAccess")
            .AllowAnonymous()
            .RequireRateLimiting("auth-strict");

        endpoints.MapPost("/api/auth/password-reset/confirm", HandleConfirmPasswordResetAsync)
            .WithTags("IdentityAccess")
            .AllowAnonymous()
            .RequireRateLimiting("auth-strict");

        return endpoints;
    }

    /// <summary>
    /// Xử lý yêu cầu truy vấn danh sách Tài khoản người dùng.
    /// </summary>
    /// <param name="useCase">Use case truy vấn danh sách.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <param name="status">Trạng thái lọc.</param>
    /// <param name="role">Vai trò lọc.</param>
    /// <param name="page">Số trang.</param>
    /// <param name="pageSize">Kích thước trang.</param>
    /// <returns>Kết quả HTTP.</returns>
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

    /// <summary>
    /// Xử lý yêu cầu lấy chi tiết Tài khoản người dùng.
    /// </summary>
    /// <param name="id">Mã định danh tài khoản.</param>
    /// <param name="useCase">Use case lấy chi tiết.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleGetUserAccountByIdAsync(
        Guid id,
        GetUserAccountByIdUseCase useCase,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(id, cancellationToken);
        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu tạo Tài khoản người dùng.
    /// </summary>
    /// <param name="request">Yêu cầu tạo tài khoản.</param>
    /// <param name="user">Thông tin người dùng hiện tại.</param>
    /// <param name="useCase">Use case tạo tài khoản.</param>
    /// <param name="auditLogRecorder">Bộ ghi Nhật ký kiểm toán.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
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
        if (result.Status is IdentityAccessAppStatus.Ok or IdentityAccessAppStatus.Created && result.Value is not null)
        {
            await RecordAuditAsync(auditLogRecorder, user, "CreateUserAccount", "UserAccount", result.Value.Id.ToString(), "Success", cancellationToken);
        }

        return ToHttpResult(result, value => $"/api/admin/users/{value.Id}");
    }

    /// <summary>
    /// Xử lý yêu cầu cập nhật Tài khoản người dùng.
    /// </summary>
    /// <param name="id">Mã định danh tài khoản.</param>
    /// <param name="request">Yêu cầu cập nhật.</param>
    /// <param name="user">Thông tin người dùng hiện tại.</param>
    /// <param name="useCase">Use case cập nhật tài khoản.</param>
    /// <param name="auditLogRecorder">Bộ ghi Nhật ký kiểm toán.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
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
        if (result.Status is IdentityAccessAppStatus.Ok or IdentityAccessAppStatus.Created)
        {
            await RecordAuditAsync(auditLogRecorder, user, "UpdateUserAccount", "UserAccount", id.ToString(), "Success", cancellationToken);
        }

        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu khóa Tài khoản người dùng.
    /// </summary>
    /// <param name="id">Mã định danh tài khoản.</param>
    /// <param name="user">Thông tin người dùng hiện tại.</param>
    /// <param name="useCase">Use case khóa tài khoản.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleLockUserAccountAsync(
        Guid id,
        ClaimsPrincipal user,
        LockUserAccountUseCase useCase,
        IAuditLogRecorder auditLogRecorder,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(id, CreateCallerContext(user), cancellationToken);
        if (result.Status is IdentityAccessAppStatus.Ok or IdentityAccessAppStatus.Created)
        {
            await RecordAuditAsync(auditLogRecorder, user, "LockUserAccount", "UserAccount", id.ToString(), "Success", cancellationToken);
        }

        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu mở khóa Tài khoản người dùng.
    /// </summary>
    /// <param name="id">Mã định danh tài khoản.</param>
    /// <param name="user">Thông tin người dùng hiện tại.</param>
    /// <param name="useCase">Use case mở khóa tài khoản.</param>
    /// <param name="auditLogRecorder">Bộ ghi Nhật ký kiểm toán.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleUnlockUserAccountAsync(
        Guid id,
        ClaimsPrincipal user,
        UnlockUserAccountUseCase useCase,
        IAuditLogRecorder auditLogRecorder,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(id, cancellationToken);
        if (result.Status is IdentityAccessAppStatus.Ok or IdentityAccessAppStatus.Created)
        {
            await RecordAuditAsync(auditLogRecorder, user, "UnlockUserAccount", "UserAccount", id.ToString(), "Success", cancellationToken);
        }

        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu xóa Tài khoản người dùng.
    /// </summary>
    /// <param name="id">Mã định danh tài khoản.</param>
    /// <param name="user">Thông tin người dùng hiện tại.</param>
    /// <param name="useCase">Use case xóa tài khoản.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleDeleteUserAccountAsync(
        Guid id,
        ClaimsPrincipal user,
        DeleteUserAccountUseCase useCase,
        IAuditLogRecorder auditLogRecorder,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(id, CreateCallerContext(user), cancellationToken);
        if (result.Status is IdentityAccessAppStatus.Ok or IdentityAccessAppStatus.Created)
        {
            await RecordAuditAsync(auditLogRecorder, user, "DeleteUserAccount", "UserAccount", id.ToString(), "Success", cancellationToken);
        }

        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu lấy danh sách credential của IntegrationClient.
    /// </summary>
    /// <param name="id">Mã định danh tài khoản.</param>
    /// <param name="useCase">Use case lấy danh sách credential.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleGetCredentialsAsync(
        Guid id,
        GetIntegrationClientCredentialsUseCase useCase,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(id, cancellationToken);
        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu tạo credential cho IntegrationClient.
    /// </summary>
    /// <param name="id">Mã định danh tài khoản.</param>
    /// <param name="request">Yêu cầu tạo credential.</param>
    /// <param name="user">Thông tin người dùng hiện tại.</param>
    /// <param name="useCase">Use case tạo credential.</param>
    /// <param name="auditLogRecorder">Bộ ghi Nhật ký kiểm toán.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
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
        if (result.Status is IdentityAccessAppStatus.Ok or IdentityAccessAppStatus.Created && result.Value is not null)
        {
            await RecordAuditAsync(auditLogRecorder, user, "CreateIntegrationClientCredential", "IntegrationClientCredential", result.Value.Credential.Id.ToString(), "Success", cancellationToken);
        }

        return ToHttpResult(result, value => $"/api/admin/users/{id}/credentials/{value.Credential.Id}");
    }

    /// <summary>
    /// Xử lý yêu cầu xoay secret credential.
    /// </summary>
    /// <param name="id">Mã định danh tài khoản.</param>
    /// <param name="credentialId">Mã định danh credential.</param>
    /// <param name="user">Thông tin người dùng hiện tại.</param>
    /// <param name="useCase">Use case xoay secret.</param>
    /// <param name="auditLogRecorder">Bộ ghi Nhật ký kiểm toán.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleRotateCredentialAsync(
        Guid id,
        Guid credentialId,
        ClaimsPrincipal user,
        RotateIntegrationClientCredentialUseCase useCase,
        IAuditLogRecorder auditLogRecorder,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(id, credentialId, cancellationToken);
        if (result.Status is IdentityAccessAppStatus.Ok or IdentityAccessAppStatus.Created)
        {
            await RecordAuditAsync(auditLogRecorder, user, "RotateIntegrationClientCredential", "IntegrationClientCredential", credentialId.ToString(), "Success", cancellationToken);
        }

        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu vô hiệu hóa credential.
    /// </summary>
    /// <param name="id">Mã định danh tài khoản.</param>
    /// <param name="credentialId">Mã định danh credential.</param>
    /// <param name="user">Thông tin người dùng hiện tại.</param>
    /// <param name="useCase">Use case vô hiệu hóa credential.</param>
    /// <param name="auditLogRecorder">Bộ ghi Nhật ký kiểm toán.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleRevokeCredentialAsync(
        Guid id,
        Guid credentialId,
        ClaimsPrincipal user,
        RevokeIntegrationClientCredentialUseCase useCase,
        IAuditLogRecorder auditLogRecorder,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(id, credentialId, cancellationToken);
        if (result.Status is IdentityAccessAppStatus.Ok or IdentityAccessAppStatus.Created)
        {
            await RecordAuditAsync(auditLogRecorder, user, "RevokeIntegrationClientCredential", "IntegrationClientCredential", credentialId.ToString(), "Success", cancellationToken);
        }

        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu truy vấn danh sách Hồ sơ người nhận EndUser.
    /// </summary>
    /// <param name="useCase">Use case truy vấn danh sách.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <param name="status">Trạng thái lọc.</param>
    /// <param name="externalUserId">Định danh hệ thống nguồn lọc.</param>
    /// <param name="page">Số trang.</param>
    /// <param name="pageSize">Kích thước trang.</param>
    /// <returns>Kết quả HTTP.</returns>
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

    /// <summary>
    /// Xử lý yêu cầu lấy chi tiết Hồ sơ người nhận EndUser theo mã định danh.
    /// </summary>
    /// <param name="id">Mã định danh hồ sơ.</param>
    /// <param name="useCase">Use case lấy chi tiết.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleGetEndUserProfileByIdAsync(
        Guid id,
        GetEndUserProfileByIdUseCase useCase,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(id, cancellationToken);
        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu tra cứu Hồ sơ người nhận EndUser theo định danh hệ thống nguồn.
    /// </summary>
    /// <param name="externalUserId">Định danh hệ thống nguồn.</param>
    /// <param name="useCase">Use case tra cứu theo định danh nguồn.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleGetEndUserProfileByExternalUserIdAsync(
        string externalUserId,
        GetEndUserProfileByExternalUserIdUseCase useCase,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(externalUserId, cancellationToken);
        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu tạo Hồ sơ người nhận EndUser.
    /// </summary>
    /// <param name="request">Yêu cầu tạo hồ sơ.</param>
    /// <param name="useCase">Use case tạo hồ sơ.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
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

    /// <summary>
    /// Xử lý yêu cầu cập nhật Hồ sơ người nhận EndUser.
    /// </summary>
    /// <param name="id">Mã định danh hồ sơ.</param>
    /// <param name="request">Yêu cầu cập nhật.</param>
    /// <param name="useCase">Use case cập nhật hồ sơ.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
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

    /// <summary>
    /// Xử lý yêu cầu khóa Hồ sơ người nhận EndUser.
    /// </summary>
    /// <param name="id">Mã định danh hồ sơ.</param>
    /// <param name="useCase">Use case khóa hồ sơ.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleLockEndUserProfileAsync(
        Guid id,
        LockEndUserProfileUseCase useCase,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(id, cancellationToken);
        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu mở khóa Hồ sơ người nhận EndUser.
    /// </summary>
    /// <param name="id">Mã định danh hồ sơ.</param>
    /// <param name="useCase">Use case mở khóa hồ sơ.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleUnlockEndUserProfileAsync(
        Guid id,
        UnlockEndUserProfileUseCase useCase,
        CancellationToken cancellationToken)
    {
        var result = await useCase.HandleAsync(id, cancellationToken);
        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu cấp JWT bằng client credentials.
    /// </summary>
    /// <param name="request">Yêu cầu cấp token.</param>
    /// <param name="useCase">Use case cấp token client credentials.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleIssueClientCredentialsTokenAsync(
        IssueClientCredentialsTokenRequest? request,
        IssueClientCredentialsTokenUseCase useCase,
        CancellationToken cancellationToken)
    {
        var appRequest = request is null
            ? null
            : new IssueClientCredentialsTokenAppRequest(request.ClientId, request.ClientSecret);
        var result = await useCase.HandleAsync(appRequest, cancellationToken);
        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu đăng nhập bằng credential nội bộ.
    /// </summary>
    /// <param name="request">Yêu cầu đăng nhập.</param>
    /// <param name="useCase">Use case đăng nhập.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleLoginAsync(
        LoginRequest? request,
        LoginUseCase useCase,
        CancellationToken cancellationToken)
    {
        var appRequest = request is null
            ? null
            : new LoginAppRequest(request.UserName, request.Password);
        var result = await useCase.HandleAsync(appRequest, cancellationToken);
        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu gửi email đặt lại mật khẩu.
    /// </summary>
    /// <param name="request">Yêu cầu đặt lại mật khẩu.</param>
    /// <param name="useCase">Use case yêu cầu đặt lại mật khẩu.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleRequestPasswordResetAsync(
        RequestPasswordResetRequest? request,
        RequestPasswordResetUseCase useCase,
        CancellationToken cancellationToken)
    {
        var appRequest = request is null
            ? null
            : new RequestPasswordResetAppRequest(request.Identifier);
        var result = await useCase.HandleAsync(appRequest, cancellationToken);
        return ToHttpResult(result);
    }

    /// <summary>
    /// Xử lý yêu cầu xác nhận đặt lại mật khẩu.
    /// </summary>
    /// <param name="request">Yêu cầu xác nhận đặt lại mật khẩu.</param>
    /// <param name="useCase">Use case xác nhận đặt lại mật khẩu.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả HTTP.</returns>
    private static async Task<IResult> HandleConfirmPasswordResetAsync(
        ConfirmPasswordResetRequest? request,
        ConfirmPasswordResetUseCase useCase,
        CancellationToken cancellationToken)
    {
        var appRequest = request is null
            ? null
            : new ConfirmPasswordResetAppRequest(request.Token, request.NewPassword);
        var result = await useCase.HandleAsync(appRequest, cancellationToken);
        return ToHttpResult(result);
    }

    /// <summary>
    /// Tạo ngữ cảnh người gọi từ claims.
    /// </summary>
    /// <param name="user">Thông tin người dùng hiện tại.</param>
    /// <returns>Ngữ cảnh người gọi.</returns>
    private static IdentityAccessCallerContext CreateCallerContext(ClaimsPrincipal user)
    {
        var subject = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
        var roles = user.Claims
            .Where(claim => claim.Type == ClaimTypes.Role)
            .Select(claim => claim.Value)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        return new IdentityAccessCallerContext(subject, roles);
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

    /// <summary>
    /// Chuyển kết quả tầng Application sang kết quả HTTP.
    /// </summary>
    /// <typeparam name="T">Kiểu dữ liệu trả về.</typeparam>
    /// <param name="result">Kết quả xử lý.</param>
    /// <param name="createdLocationFactory">Hàm tạo đường dẫn tài nguyên khi tạo mới.</param>
    /// <returns>Kết quả HTTP tương ứng.</returns>
    private static IResult ToHttpResult<T>(IdentityAccessAppResult<T> result, Func<T, string>? createdLocationFactory = null)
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

/// <summary>
/// Yêu cầu tạo Tài khoản người dùng.
/// </summary>
/// <param name="UserName">Tên đăng nhập.</param>
/// <param name="Email">Email.</param>
/// <param name="DisplayName">Tên hiển thị.</param>
/// <param name="Role">Vai trò.</param>
/// <param name="Password">Mật khẩu plaintext.</param>
public sealed record CreateUserAccountRequest(
    string? UserName,
    string? Email,
    string? DisplayName,
    string? Role,
    string? Password);

/// <summary>
/// Yêu cầu cập nhật Tài khoản người dùng.
/// </summary>
/// <param name="UserName">Tên đăng nhập.</param>
/// <param name="Email">Email.</param>
/// <param name="DisplayName">Tên hiển thị.</param>
/// <param name="Role">Vai trò.</param>
/// <param name="Password">Mật khẩu plaintext mới.</param>
public sealed record UpdateUserAccountRequest(
    string? UserName,
    string? Email,
    string? DisplayName,
    string? Role,
    string? Password);

/// <summary>
/// Yêu cầu tạo Thông tin xác thực IntegrationClient.
/// </summary>
/// <param name="ClientId">ClientId tùy chọn.</param>
/// <param name="ExpiresAtUtc">Thời điểm hết hạn.</param>
public sealed record CreateIntegrationClientCredentialRequest(
    string? ClientId,
    DateTime? ExpiresAtUtc);

/// <summary>
/// Yêu cầu cấp token bằng client credentials.
/// </summary>
/// <param name="ClientId">ClientId.</param>
/// <param name="ClientSecret">Client secret.</param>
public sealed record IssueClientCredentialsTokenRequest(
    string? ClientId,
    string? ClientSecret);

/// <summary>
/// Yêu cầu đăng nhập bằng credential nội bộ.
/// </summary>
/// <param name="UserName">Tên đăng nhập.</param>
/// <param name="Password">Mật khẩu.</param>
public sealed record LoginRequest(
    string? UserName,
    string? Password);

/// <summary>
/// Yêu cầu gửi email đặt lại mật khẩu.
/// </summary>
/// <param name="Identifier">Email hoặc tên đăng nhập.</param>
public sealed record RequestPasswordResetRequest(string? Identifier);

/// <summary>
/// Yêu cầu xác nhận đặt lại mật khẩu.
/// </summary>
/// <param name="Token">Token đặt lại mật khẩu.</param>
/// <param name="NewPassword">Mật khẩu mới.</param>
public sealed record ConfirmPasswordResetRequest(string? Token, string? NewPassword);

/// <summary>
/// Yêu cầu tạo Hồ sơ người nhận EndUser.
/// </summary>
/// <param name="ExternalUserId">Định danh hệ thống nguồn.</param>
/// <param name="DisplayName">Tên hiển thị.</param>
/// <param name="Email">Email liên hệ.</param>
/// <param name="PhoneNumber">Số điện thoại liên hệ.</param>
public sealed record CreateEndUserProfileRequest(
    string? ExternalUserId,
    string? DisplayName,
    string? Email,
    string? PhoneNumber);

/// <summary>
/// Yêu cầu cập nhật Hồ sơ người nhận EndUser.
/// </summary>
/// <param name="DisplayName">Tên hiển thị.</param>
/// <param name="Email">Email liên hệ.</param>
/// <param name="PhoneNumber">Số điện thoại liên hệ.</param>
public sealed record UpdateEndUserProfileRequest(
    string? DisplayName,
    string? Email,
    string? PhoneNumber);
