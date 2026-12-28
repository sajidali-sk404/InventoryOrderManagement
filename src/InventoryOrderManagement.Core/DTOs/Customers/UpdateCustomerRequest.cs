using System.ComponentModel.DataAnnotations;

namespace InventoryOrderManagement.Core.DTOs.Customers;

/// <summary>
/// Request body for updating a customer's details.
/// </summary>
public sealed class UpdateCustomerRequest
{
    /// <summary>
    /// Customer's full name.
    /// </summary>
    [Required]
    [StringLength(200, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    /// <summary>
    /// Unique email address. Stored in lower case.
    /// </summary>
    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Optional contact phone number.
    /// </summary>
    [Phone]
    [StringLength(30)]
    public string? Phone { get; set; }

    /// <summary>
    /// Optional mailing address.
    /// </summary>
    [StringLength(500)]
    public string? Address { get; set; }
}
