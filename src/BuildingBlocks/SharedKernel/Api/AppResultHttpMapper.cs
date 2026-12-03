using BuildingBlocks.SharedKernel.Application;
using Microsoft.AspNetCore.Http;

namespace BuildingBlocks.SharedKernel.Api;

/// <summary>
/// Bộ ánh xạ kết quả tầng Application sang kết quả HTTP dùng chung cho các module.
/// </summary>
public static class AppResultHttpMapper
{
    /// <summary>
    /// Chuyển kết quả tầng Application sang kết quả HTTP tương ứng.
    /// </summary>
    /// <typeparam name="T">Kiểu dữ liệu trả về.</typeparam>
    /// <param name="result">Kết quả xử lý từ tầng Application.</param>
    /// <param name="createdLocationFactory">Hàm tạo đường dẫn tài nguyên khi tạo mới (tùy chọn).</param>
    /// <returns>Kết quả HTTP tương ứng.</returns>
    public static IResult ToHttpResult<T>(AppResult<T> result, Func<T, string>? createdLocationFactory = null)
    {
        ArgumentNullException.ThrowIfNull(result);

        return result.Status switch
        {
            AppStatus.Ok => Results.Ok(result.Value),
            AppStatus.Created => createdLocationFactory is not null && result.Value is not null
                ? Results.Created(createdLocationFactory(result.Value), result.Value)
                : Results.Ok(result.Value),
            AppStatus.ValidationError => Results.ValidationProblem(
                result.ValidationErrors ?? new Dictionary<string, string[]>(),
                title: "Validation Error",
                detail: "One or more validation errors occurred.",
                statusCode: StatusCodes.Status400BadRequest,
                extensions: new Dictionary<string, object?> { ["code"] = ApiProblemCodes.ValidationError }),
            AppStatus.NotFound => Results.Problem(
                title: "Not Found",
                detail: "The requested resource was not found.",
                statusCode: StatusCodes.Status404NotFound,
                extensions: new Dictionary<string, object?> { ["code"] = ApiProblemCodes.NotFound }),
            AppStatus.Conflict => Results.Problem(
                title: "Conflict",
                detail: "The request conflicts with the current state of the resource.",
                statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?> { ["code"] = ApiProblemCodes.Conflict }),
            AppStatus.Unauthorized => Results.Problem(
                title: "Unauthorized",
                detail: "Authentication failed or credentials are invalid.",
                statusCode: StatusCodes.Status401Unauthorized,
                extensions: new Dictionary<string, object?> { ["code"] = ApiProblemCodes.Unauthorized }),
            AppStatus.Forbidden => Results.Problem(
                title: "Forbidden",
                detail: "You do not have permission to access this resource.",
                statusCode: StatusCodes.Status403Forbidden,
                extensions: new Dictionary<string, object?> { ["code"] = ApiProblemCodes.Forbidden }),
            _ => Results.Problem(
                title: "Unexpected Error",
                detail: "Unexpected application result status.",
                statusCode: StatusCodes.Status500InternalServerError,
                extensions: new Dictionary<string, object?> { ["code"] = ApiProblemCodes.UnexpectedError })
        };
    }
}
