using TemplateConfiguration.Application.Abstractions;
using BuildingBlocks.SharedKernel.Application;

namespace TemplateConfiguration.Application.IntegrationEventRoutes;

/// <summary>
/// Use case lấy chi tiết Định tuyến sự kiện tích hợp.
/// </summary>
public sealed class GetIntegrationEventRouteByIdUseCase
{
    private readonly IIntegrationEventRouteRepository _repository;

    /// <summary>
    /// Khởi tạo use case lấy chi tiết Định tuyến sự kiện tích hợp.
    /// </summary>
    /// <param name="repository">Repository Định tuyến sự kiện tích hợp.</param>
    public GetIntegrationEventRouteByIdUseCase(IIntegrationEventRouteRepository repository)
    {
        _repository = repository;
    }

    /// <summary>
    /// Xử lý yêu cầu lấy chi tiết Định tuyến sự kiện tích hợp.
    /// </summary>
    /// <param name="id">Mã định danh định tuyến.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Kết quả chi tiết định tuyến.</returns>
    public async Task<AppResult<IntegrationEventRouteDto>> HandleAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            return AppResult<IntegrationEventRouteDto>.Validation(
                new Dictionary<string, string[]> { ["id"] = ["Id is required."] });
        }

        var route = await _repository.GetByIdAsync(id, cancellationToken);
        if (route is null)
        {
            return AppResult<IntegrationEventRouteDto>.NotFound();
        }

        return AppResult<IntegrationEventRouteDto>.Ok(IntegrationEventRouteMapping.ToDto(route));
    }
}
