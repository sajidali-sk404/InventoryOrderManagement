using System.ComponentModel.DataAnnotations;
using InventoryOrderManagement.Core.Enums;

namespace InventoryOrderManagement.Core.DTOs.Orders;

/// <summary>
/// Request body for moving an order to the next fulfilment status.
/// </summary>
public sealed class UpdateOrderStatusRequest
{
    /// <summary>
    /// Target status. Allowed transitions: Pending to Confirmed, Confirmed to Shipped, Shipped to Delivered.
    /// </summary>
    [Required]
    [EnumDataType(typeof(OrderStatus))]
    public OrderStatus? Status { get; set; }
}
