using System.ComponentModel.DataAnnotations;

namespace InventoryOrderManagement.Core.DTOs.Orders;

/// <summary>
/// Request body for placing a new order.
/// </summary>
public sealed class CreateOrderRequest
{
    /// <summary>
    /// Identifier of the customer placing the order.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int CustomerId { get; set; }

    /// <summary>
    /// Products and quantities to order. At least one item is required.
    /// </summary>
    [Required]
    [MinLength(1)]
    public List<OrderItemRequest> Items { get; set; } = [];
}
