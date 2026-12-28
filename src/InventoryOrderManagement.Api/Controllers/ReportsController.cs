using InventoryOrderManagement.Core.DTOs.Reports;
using InventoryOrderManagement.Core.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace InventoryOrderManagement.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Produces("application/json")]
public sealed class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    /// <summary>
    /// Returns active products whose stock is at or below their reorder level.
    /// Calls the sp_GetLowStockProducts stored procedure.
    /// </summary>
    [HttpGet("low-stock")]
    [ProducesResponseType(typeof(IReadOnlyList<LowStockProductDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LowStockProductDto>>> GetLowStock(CancellationToken cancellationToken)
    {
        var products = await _reportService.GetLowStockProductsAsync(cancellationToken);
        return Ok(products);
    }

    /// <summary>
    /// Returns order count, revenue, and average order value for a date range, excluding cancelled orders.
    /// Calls the sp_GetSalesSummary stored procedure.
    /// </summary>
    [HttpGet("sales")]
    [ProducesResponseType(typeof(SalesSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SalesSummaryDto>> GetSalesSummary(
        [FromQuery] SalesReportQuery query,
        CancellationToken cancellationToken)
    {
        var summary = await _reportService.GetSalesSummaryAsync(query.From!.Value, query.To!.Value, cancellationToken);
        return Ok(summary);
    }

    /// <summary>
    /// Returns products ranked by total quantity sold, excluding cancelled orders.
    /// Calls the sp_GetTopSellingProducts stored procedure.
    /// </summary>
    [HttpGet("top-products")]
    [ProducesResponseType(typeof(IReadOnlyList<TopSellingProductDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<TopSellingProductDto>>> GetTopProducts(
        [FromQuery] TopProductsQuery query,
        CancellationToken cancellationToken)
    {
        var products = await _reportService.GetTopSellingProductsAsync(query.Top, cancellationToken);
        return Ok(products);
    }
}
