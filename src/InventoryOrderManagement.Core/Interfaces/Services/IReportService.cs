using InventoryOrderManagement.Core.DTOs.Reports;

namespace InventoryOrderManagement.Core.Interfaces.Services;

public interface IReportService
{
    Task<IReadOnlyList<LowStockProductDto>> GetLowStockProductsAsync(CancellationToken cancellationToken = default);

    Task<SalesSummaryDto> GetSalesSummaryAsync(
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TopSellingProductDto>> GetTopSellingProductsAsync(
        int top,
        CancellationToken cancellationToken = default);
}
