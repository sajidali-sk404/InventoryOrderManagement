using InventoryOrderManagement.Core.Enums;

namespace InventoryOrderManagement.Core.DTOs.Orders;

/// <summary>
/// Full order details, including line items and the customer's name.
/// </summary>
public sealed record OrderDto(
    int Id,
    string OrderNumber,
    int CustomerId,
    string CustomerName,
    DateTime OrderDate,
    OrderStatus Status,
    decimal TotalAmount,
    IReadOnlyList<OrderItemDto> Items);
