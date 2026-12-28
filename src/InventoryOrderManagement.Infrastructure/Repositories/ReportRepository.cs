using InventoryOrderManagement.Core.DTOs.Reports;
using InventoryOrderManagement.Core.Interfaces.Repositories;
using InventoryOrderManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InventoryOrderManagement.Infrastructure.Repositories;

/// <summary>
/// Calls the report stored procedures. Interpolated values become SQL parameters,
/// so user input is never concatenated into the SQL text.
/// </summary>
public sealed class ReportRepository : IReportRepository
{
    private readonly InventoryDbContext _context;

    public ReportRepository(InventoryDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<LowStockProductDto>> GetLowStockProductsAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.Database
            .SqlQuery<LowStockProductDto>($"EXEC [dbo].[sp_GetLowStockProducts]")
            .ToListAsync(cancellationToken);
    }

    public async Task<SalesSummaryDto> GetSalesSummaryAsync(
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default)
    {
        // EXEC is not composable, so fetch the single aggregate row first and pick it on the client.
        var rows = await _context.Database
            .SqlQuery<SalesSummaryDto>($"EXEC [dbo].[sp_GetSalesSummary] @From = {from}, @To = {to}")
            .ToListAsync(cancellationToken);

        return rows.Single();
    }

    public async Task<IReadOnlyList<TopSellingProductDto>> GetTopSellingProductsAsync(
        int top,
        CancellationToken cancellationToken = default)
    {
        return await _context.Database
            .SqlQuery<TopSellingProductDto>($"EXEC [dbo].[sp_GetTopSellingProducts] @Top = {top}")
            .ToListAsync(cancellationToken);
    }
}
