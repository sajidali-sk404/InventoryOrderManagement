namespace InventoryOrderManagement.Core.DTOs.Products;

/// <summary>
/// Product data returned by the API.
/// </summary>
public sealed record ProductDto(
    int Id,
    string Name,
    string Sku,
    string? Description,
    decimal Price,
    int StockQuantity,
    int ReorderLevel,
    int CategoryId,
    string CategoryName,
    bool IsActive,
    bool IsLowStock,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
