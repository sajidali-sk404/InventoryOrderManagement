using System.ComponentModel.DataAnnotations;

namespace InventoryOrderManagement.Core.DTOs.Orders;

/// <summary>
/// A single product and quantity in a new order.
/// </summary>
public sealed class OrderItemRequest
{
    /// <summary>
    /// Identifier of the product to order.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int ProductId { get; set; }

    /// <summary>
    /// Number of units to order.
    /// </summary>
    [Range(1, 1_000_000)]
    public int Quantity { get; set; }
}
