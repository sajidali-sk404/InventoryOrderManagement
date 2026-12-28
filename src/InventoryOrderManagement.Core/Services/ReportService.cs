using InventoryOrderManagement.Core.DTOs.Reports;
using InventoryOrderManagement.Core.Exceptions;
using InventoryOrderManagement.Core.Interfaces.Repositories;
using InventoryOrderManagement.Core.Interfaces.Services;

namespace InventoryOrderManagement.Core.Services;

public sealed class ReportService : IReportService
{
    private const int MaximumTopProducts = 50;

    private readonly IReportRepository _reportRepository;

    public ReportService(IReportRepository reportRepository)
    {
        _reportRepository = reportRepository;
    }

    public Task<IReadOnlyList<LowStockProductDto>> GetLowStockProductsAsync(
        CancellationToken cancellationToken = default)
    {
        return _reportRepository.GetLowStockProductsAsync(cancellationToken);
    }

    public Task<SalesSummaryDto> GetSalesSummaryAsync(
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default)
    {
        if (from > to)
        {
            throw new DomainException("The 'from' date must be earlier than or equal to the 'to' date.");
        }

        return _reportRepository.GetSalesSummaryAsync(from, to, cancellationToken);
    }

    public Task<IReadOnlyList<TopSellingProductDto>> GetTopSellingProductsAsync(
        int top,
        CancellationToken cancellationToken = default)
    {
        if (top < 1 || top > MaximumTopProducts)
        {
            throw new DomainException($"'top' must be between 1 and {MaximumTopProducts}.");
        }

        return _reportRepository.GetTopSellingProductsAsync(top, cancellationToken);
    }
}
