namespace InventoryOrderManagement.Core.DTOs.Orders;

/// <summary>
/// An order line with the price captured when the order was placed.
/// </summary>
public sealed record OrderItemDto(
    int ProductId,
    string ProductName,
    string Sku,
    int Quantity,
    decimal UnitPrice)
{
    public decimal LineTotal => Quantity * UnitPrice;
}
