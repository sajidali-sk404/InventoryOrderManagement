using System.ComponentModel.DataAnnotations;

namespace InventoryOrderManagement.Core.DTOs.Products;

/// <summary>
/// Query string filters and paging options for listing products.
/// </summary>
public sealed class ProductQueryParameters
{
    /// <summary>
    /// Optional text matched against product name or SKU.
    /// </summary>
    public string? Search { get; set; }

    /// <summary>
    /// Optional category filter.
    /// </summary>
    public int? CategoryId { get; set; }

    /// <summary>
    /// One-based page number.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    /// <summary>
    /// Number of products per page (maximum 100).
    /// </summary>
    [Range(1, 100)]
    public int PageSize { get; set; } = 10;

    /// <summary>
    /// When true, only active products at or below their reorder level are returned.
    /// </summary>
    public bool LowStockOnly { get; set; }
}
