using System.ComponentModel.DataAnnotations;
using InventoryOrderManagement.Core.Enums;

namespace InventoryOrderManagement.Core.DTOs.Orders;

/// <summary>
/// Filters and paging options for listing orders.
/// </summary>
public sealed class OrderQueryParameters
{
    /// <summary>
    /// Optional order status filter.
    /// </summary>
    public OrderStatus? Status { get; set; }

    /// <summary>
    /// Optional customer filter.
    /// </summary>
    public int? CustomerId { get; set; }

    /// <summary>
    /// Optional inclusive lower bound for the order date (UTC).
    /// </summary>
    public DateTime? From { get; set; }

    /// <summary>
    /// Optional inclusive upper bound for the order date (UTC).
    /// </summary>
    public DateTime? To { get; set; }

    /// <summary>
    /// One-based page number.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    /// <summary>
    /// Number of orders per page (maximum 100).
    /// </summary>
    [Range(1, 100)]
    public int PageSize { get; set; } = 10;
}
