using System.ComponentModel.DataAnnotations;

namespace InventoryOrderManagement.Core.DTOs.Products;

/// <summary>
/// Request body for updating product details. Stock is changed only through stock endpoints.
/// </summary>
public sealed class UpdateProductRequest
{
    /// <summary>
    /// Product display name.
    /// </summary>
    [Required]
    [StringLength(200, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Unique stock keeping unit.
    /// </summary>
    [Required]
    [StringLength(50, MinimumLength = 2)]
    public string Sku { get; set; } = string.Empty;

    /// <summary>
    /// Optional product description.
    /// </summary>
    [StringLength(1000)]
    public string? Description { get; set; }

    /// <summary>
    /// Unit selling price.
    /// </summary>
    [Range(typeof(decimal), "0.01", "9999999999999999.99")]
    public decimal Price { get; set; }

    /// <summary>
    /// Stock level at or below which the product is considered low on stock.
    /// </summary>
    [Range(0, int.MaxValue)]
    public int ReorderLevel { get; set; }

    /// <summary>
    /// Identifier of the category the product belongs to.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int CategoryId { get; set; }
}
