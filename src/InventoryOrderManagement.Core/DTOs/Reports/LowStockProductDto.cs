namespace InventoryOrderManagement.Core.DTOs.Reports;

/// <summary>
/// Active product whose stock is at or below its reorder level.
/// </summary>
public sealed class LowStockProductDto
{
    public int ProductId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Sku { get; set; } = string.Empty;

    public string CategoryName { get; set; } = string.Empty;

    public int StockQuantity { get; set; }

    public int ReorderLevel { get; set; }
}
