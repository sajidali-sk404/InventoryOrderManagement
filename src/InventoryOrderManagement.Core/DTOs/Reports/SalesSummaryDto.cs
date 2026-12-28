namespace InventoryOrderManagement.Core.DTOs.Reports;

/// <summary>
/// Aggregated sales for a date range, excluding cancelled orders.
/// </summary>
public sealed class SalesSummaryDto
{
    public int TotalOrders { get; set; }

    public decimal TotalRevenue { get; set; }

    public decimal AverageOrderValue { get; set; }
}
