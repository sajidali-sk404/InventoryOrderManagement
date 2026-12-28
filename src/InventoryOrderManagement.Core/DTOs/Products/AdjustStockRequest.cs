using System.ComponentModel.DataAnnotations;

namespace InventoryOrderManagement.Core.DTOs.Products;

/// <summary>
/// Request body for adjusting stock. Positive values add stock; negative values remove it.
/// </summary>
public sealed class AdjustStockRequest
{
    /// <summary>
    /// Signed stock change. Cannot be zero. Example: 25 or -5.
    /// </summary>
    [Range(-1_000_000, 1_000_000)]
    public int Change { get; set; }

    /// <summary>
    /// Why the stock was adjusted. Stored in the stock movement audit trail.
    /// </summary>
    [Required]
    [StringLength(250, MinimumLength = 2)]
    public string Reason { get; set; } = string.Empty;
}
