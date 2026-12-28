using System.ComponentModel.DataAnnotations;

namespace InventoryOrderManagement.Core.DTOs.Categories;

/// <summary>
/// Request body for replacing a category's editable fields.
/// </summary>
public sealed class UpdateCategoryRequest
{
    /// <summary>
    /// Unique category name.
    /// </summary>
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Optional description of the category.
    /// </summary>
    [StringLength(500)]
    public string? Description { get; set; }
}
