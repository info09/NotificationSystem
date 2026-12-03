using BuildingBlocks.SharedKernel.Constants;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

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

        endpoints.MapGroup("/api/admin/users")
            .WithTags("IdentityAccess")
            .RequireAuthorization(RbacPolicies.SystemAdministrator)
            .MapUserAccountEndpoints();

        endpoints.MapGroup("/api/admin/end-user-profiles")
            .WithTags("IdentityAccess")
            .RequireAuthorization(RbacPolicies.SystemAdministrator)
            .MapEndUserProfileEndpoints();

        endpoints.MapAuthEndpoints();

        return endpoints;
    }
}
