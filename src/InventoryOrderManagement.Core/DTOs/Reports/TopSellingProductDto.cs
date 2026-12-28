namespace InventoryOrderManagement.Core.DTOs.Reports;

/// <summary>
/// Product ranked by total units sold, excluding cancelled orders.
/// </summary>
public sealed class TopSellingProductDto
{
    public int ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public int TotalQuantitySold { get; set; }
}
