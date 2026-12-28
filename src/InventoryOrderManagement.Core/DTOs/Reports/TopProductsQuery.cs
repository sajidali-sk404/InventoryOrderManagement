using System.ComponentModel.DataAnnotations;

namespace InventoryOrderManagement.Core.DTOs.Reports;

/// <summary>
/// Query string parameters for the top-selling products report.
/// </summary>
public sealed class TopProductsQuery
{
    /// <summary>
    /// Number of products to return (1 to 50).
    /// </summary>
    [Range(1, 50)]
    public int Top { get; set; } = 5;
}
