namespace InventoryOrderManagement.Core.Entities;

/// <summary>
/// Audit record for a single stock change. Positive quantities add stock, negative quantities remove it.
/// </summary>
public class StockMovement : BaseEntity
{
    public int ProductId { get; set; }

    public Product Product { get; set; } = null!;

    public int Change { get; set; }

    public string Reason { get; set; } = string.Empty;
}
