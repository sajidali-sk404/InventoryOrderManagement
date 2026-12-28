using System.ComponentModel.DataAnnotations;

namespace InventoryOrderManagement.Core.DTOs.Reports;

/// <summary>
/// Query string parameters for the sales summary report.
/// </summary>
public sealed class SalesReportQuery
{
    /// <summary>
    /// Inclusive start of the order date range (ISO 8601, UTC).
    /// </summary>
    [Required]
    public DateTime? From { get; set; }

    /// <summary>
    /// Inclusive end of the order date range (ISO 8601, UTC).
    /// </summary>
    [Required]
    public DateTime? To { get; set; }
}
