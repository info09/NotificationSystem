using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Api.OpenApi;

/// <summary>
/// Transformer tài liệu OpenAPI: bổ sung thông tin API (Info), mô tả nhóm (tags) và
/// khai báo security scheme Bearer (JWT) để Scalar hiển thị nút Authorize rõ ràng.
/// </summary>
internal sealed class OpenApiInfoAndSecurityDocumentTransformer : IOpenApiDocumentTransformer
{
    internal const string BearerSchemeName = "Bearer";

    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        document.Info.Title = "Notification System API";
        document.Info.Version = "v1";
        document.Info.Description =
            "API của Notification System (Modular Monolith .NET 10): tiếp nhận/tra cứu Thông báo, "
            + "Sự kiện tích hợp, Thông báo trong ứng dụng, quản trị cấu hình và vận hành (DLQ/Resend/Audit). "
            + "Hầu hết endpoint yêu cầu JWT Bearer (RBAC); các endpoint xác thực và health là ẩn danh.";

        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[BearerSchemeName] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Dán access token JWT (do Keycloak phát, hoặc token nội bộ trong giai đoạn chuyển tiếp). "
                + "Không cần thêm tiền tố 'Bearer'."
        };

        document.Tags ??= new HashSet<OpenApiTag>();
        AddOrUpdateTag(document, "Notification", "Tạo và tra cứu Thông báo.");
        AddOrUpdateTag(document, "InAppNotification", "Thông báo trong ứng dụng cho Người dùng cuối (pull/polling, đánh dấu đã đọc).");
        AddOrUpdateTag(document, "NotificationDeliveryHistory", "Lịch sử/Lần thử gửi của Thông báo.");
        AddOrUpdateTag(document, "IntegrationMessaging", "Tiếp nhận Sự kiện tích hợp từ hệ thống nguồn.");
        AddOrUpdateTag(document, "TemplateConfiguration", "Cấu hình quản trị: Mẫu thông báo, Cấu hình kênh, Định tuyến sự kiện tích hợp.");
        AddOrUpdateTag(document, "Administration", "Vận hành: Tổng quan, Hàng đợi thư chết, Gửi lại, Nhật ký kiểm toán.");
        AddOrUpdateTag(document, "IdentityAccess", "Xác thực và quản trị tài khoản/hồ sơ người nhận.");

        return Task.CompletedTask;
    }

    private static void AddOrUpdateTag(OpenApiDocument document, string name, string description)
    {
        var existing = document.Tags!.FirstOrDefault(tag => tag.Name == name);
        if (existing is null)
        {
            document.Tags!.Add(new OpenApiTag { Name = name, Description = description });
        }
        else
        {
            existing.Description = description;
        }
    }
}

/// <summary>
/// Transformer thao tác OpenAPI: với endpoint yêu cầu xác thực (không AllowAnonymous),
/// gắn yêu cầu security Bearer và bổ sung mô tả phản hồi 401/403 để tài liệu rõ ràng.
/// </summary>
internal sealed class OpenApiSecurityRequirementOperationTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
        var allowAnonymous = metadata.OfType<IAllowAnonymous>().Any();
        var requiresAuthorization = metadata.OfType<IAuthorizeData>().Any();

        if (!requiresAuthorization || allowAnonymous)
        {
            return Task.CompletedTask;
        }

        operation.Security ??= new List<OpenApiSecurityRequirement>();
        operation.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(OpenApiInfoAndSecurityDocumentTransformer.BearerSchemeName, context.Document)] = new List<string>()
        });

        operation.Responses ??= new OpenApiResponses();
        operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Chưa xác thực (thiếu/không hợp lệ token)." });
        operation.Responses.TryAdd("403", new OpenApiResponse { Description = "Không đủ quyền (RBAC)." });

        return Task.CompletedTask;
    }
}
