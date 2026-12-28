using System.ComponentModel.DataAnnotations.Schema;

namespace InventoryOrderManagement.Core.DTOs.Reports;

/// <summary>
/// Aggregated sales for a date range, excluding cancelled orders.
/// </summary>
public sealed class SalesSummaryDto
{
    public int TotalOrders { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalRevenue { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal AverageOrderValue { get; set; }
}
