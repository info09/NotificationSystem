using Administration.Presentation;
using Api.HealthChecks;
using Api.Modules;
using Api.OpenApi;
using BuildingBlocks.Observability;
using BuildingBlocks.Observability.Correlation;
using BuildingBlocks.Observability.Logging;
using BuildingBlocks.Observability.OpenTelemetry;
using BuildingBlocks.SharedKernel.Api;
using Delivery.Presentation;
using IdentityAccess.Presentation;
using IntegrationMessaging.Presentation;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Notification.Infrastructure.Persistence;
using Notification.Presentation;
using Scalar.AspNetCore;
using Serilog;
using TemplateConfiguration.Presentation;

var builder = WebApplication.CreateBuilder(args);

builder.UseStructuredLogging();
builder.AddOpenTelemetryObservability(instrumentAspNetCore: true);

builder.Services.AddModules(builder.Configuration);
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<OpenApiInfoAndSecurityDocumentTransformer>();
    options.AddOperationTransformer<OpenApiSecurityRequirementOperationTransformer>();
});
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
        var correlationId = context.HttpContext.Request.Headers["X-Correlation-Id"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            context.ProblemDetails.Extensions["correlationId"] = correlationId;
        }

        if (!context.ProblemDetails.Extensions.ContainsKey("code"))
        {
            context.ProblemDetails.Extensions["code"] = context.ProblemDetails.Status switch
            {
                StatusCodes.Status400BadRequest => ApiProblemCodes.ValidationError,
                StatusCodes.Status401Unauthorized => ApiProblemCodes.Unauthorized,
                StatusCodes.Status403Forbidden => ApiProblemCodes.Forbidden,
                StatusCodes.Status404NotFound => ApiProblemCodes.NotFound,
                StatusCodes.Status409Conflict => ApiProblemCodes.Conflict,
                StatusCodes.Status429TooManyRequests => ApiProblemCodes.RateLimitExceeded,
                _ => ApiProblemCodes.UnexpectedError
            };
        }
    };
});

builder.Services.AddSingleton<RabbitMqTcpHealthCheck>();
builder.Services.AddHealthChecks()
    .AddDbContextCheck<NotificationDbContext>("database", tags: ["ready"])
    .AddCheck<RabbitMqTcpHealthCheck>("rabbitmq", tags: ["ready"]);

var app = builder.Build();

app.UseCorrelationId();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSerilogRequestLogging();

app.UseCors("DefaultCors");
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapGet("/", () => Results.Ok(new { service = "NotificationSystem.Api", status = "running" }))
    .AllowAnonymous();
app.MapHealthChecks("/health", new HealthCheckOptions
{
    Predicate = _ => false
}).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
}).AllowAnonymous();

app.MapOpenApi().AllowAnonymous();
app.MapScalarApiReference().AllowAnonymous();

app.MapNotificationEndpoints();
app.MapAdministrationEndpoints();
app.MapDeliveryEndpoints();
app.MapIdentityAccessEndpoints();
app.MapTemplateConfigurationEndpoints();
app.MapIntegrationMessagingEndpoints();

// Gọi Configure của mỗi module
foreach (var module in app.Services.GetServices<IModuleInitializer>())
{
    module.Configure(app.Services, app.Environment);
}

app.Run();

/// <summary>
/// Điểm vào của ứng dụng API, dùng cho cấu hình host và kiểm thử tích hợp.
/// </summary>
public partial class Program { }
