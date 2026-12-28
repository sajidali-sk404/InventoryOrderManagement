namespace InventoryOrderManagement.Core.DTOs.Customers;

/// <summary>
/// Customer data returned by the API.
/// </summary>
public sealed record CustomerDto(
    int Id,
    string FullName,
    string Email,
    string? Phone,
    string? Address,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
