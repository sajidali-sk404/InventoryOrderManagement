namespace InventoryOrderManagement.Core.DTOs.Categories;

/// <summary>
/// Category data returned by the API.
/// </summary>
public sealed record CategoryDto(
    int Id,
    string Name,
    string? Description,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
