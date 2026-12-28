using InventoryOrderManagement.Core.Enums;

namespace InventoryOrderManagement.Core.DTOs.Orders;

/// <summary>
/// Lightweight order row returned by the paged order list.
/// </summary>
public sealed record OrderSummaryDto(
    int Id,
    string OrderNumber,
    int CustomerId,
    string CustomerName,
    DateTime OrderDate,
    OrderStatus Status,
    decimal TotalAmount);
