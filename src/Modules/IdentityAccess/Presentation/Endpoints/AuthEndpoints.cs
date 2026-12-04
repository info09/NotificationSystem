using IdentityAccess.Application.Authentication;
using IdentityAccess.Application.IntegrationClientCredentials;
using IdentityAccess.Application.PasswordReset;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using static IdentityAccess.Presentation.IdentityAccessEndpointHelpers;

using static BuildingBlocks.SharedKernel.Api.AppResultHttpMapper;
namespace IdentityAccess.Presentation;

/// <summary>
/// Ánh xạ endpoint xác thực: đăng nhập, client credentials và đặt lại mật khẩu.
/// </summary>
internal static class AuthEndpoints
{
    /// <summary>
    /// Đăng ký các endpoint xác thực (ẩn danh, giới hạn tần suất) vào route builder.
    /// </summary>
    /// <param name="endpoints">Route builder của ứng dụng.</param>
    /// <returns>Route builder để chuỗi cấu hình.</returns>
    internal static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/auth/client-credentials/token", HandleIssueClientCredentialsTokenAsync)
            .WithName("IssueClientCredentialsToken")
            .WithSummary("Phát token theo client credentials (giai đoạn chuyển tiếp)")
            .WithTags("IdentityAccess")
            .AllowAnonymous()
            .RequireRateLimiting("auth-strict");

        endpoints.MapPost("/api/auth/login", HandleLoginAsync)
            .WithName("Login")
            .WithSummary("Đăng nhập (giai đoạn chuyển tiếp)")
            .WithTags("IdentityAccess")
            .AllowAnonymous()
            .RequireRateLimiting("auth-strict");

        endpoints.MapPost("/api/auth/password-reset/request", HandleRequestPasswordResetAsync)
            .WithName("RequestPasswordReset")
            .WithSummary("Yêu cầu đặt lại mật khẩu (giai đoạn chuyển tiếp)")
            .WithTags("IdentityAccess")
            .AllowAnonymous()
            .RequireRateLimiting("auth-strict");

        endpoints.MapPost("/api/auth/password-reset/confirm", HandleConfirmPasswordResetAsync)
            .WithName("ConfirmPasswordReset")
            .WithSummary("Xác nhận đặt lại mật khẩu (giai đoạn chuyển tiếp)")
            .WithTags("IdentityAccess")
            .AllowAnonymous()
            .RequireRateLimiting("auth-strict");

        return endpoints;
    }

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
}
