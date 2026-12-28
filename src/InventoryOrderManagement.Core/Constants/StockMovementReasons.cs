namespace InventoryOrderManagement.Core.Constants;

/// <summary>
/// Human-readable reasons stored on stock movement audit rows.
/// </summary>
public static class StockMovementReasons
{
    public const string InitialStock = "Initial stock";
    public const string StockAdjustment = "Stock adjustment";

    public static string OrderCreated(string orderNumber) => $"Order {orderNumber} created";

    public static string OrderCancelled(string orderNumber) => $"Order {orderNumber} cancelled";
}
