using InventoryOrderManagement.Core.Exceptions;

namespace InventoryOrderManagement.Core.Entities;

public class Product : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public string Sku { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal Price { get; set; }

    public int StockQuantity { get; private set; }

    public int ReorderLevel { get; set; }

    public int CategoryId { get; set; }

    public Category Category { get; set; } = null!;

    public bool IsActive { get; private set; } = true;

    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public ICollection<StockMovement> StockMovements { get; set; } = new List<StockMovement>();

    /// <summary>
    /// Sets the opening stock when a product is first created.
    /// </summary>
    public void SetInitialStock(int quantity)
    {
        if (quantity < 0)
        {
            throw new DomainException("Stock quantity cannot be negative.");
        }

        StockQuantity = quantity;
    }

    /// <summary>
    /// Removes stock after checking that enough units are available.
    /// </summary>
    public void DecreaseStock(int quantity)
    {
        if (quantity <= 0)
        {
            throw new DomainException("The quantity to remove must be greater than zero.");
        }

        if (quantity > StockQuantity)
        {
            throw new InsufficientStockException(Id, quantity, StockQuantity);
        }

        StockQuantity -= quantity;
    }

    /// <summary>
    /// Adds stock. Quantities must be positive so stock changes are always explicit.
    /// </summary>
    public void IncreaseStock(int quantity)
    {
        if (quantity <= 0)
        {
            throw new DomainException("The quantity to add must be greater than zero.");
        }

        StockQuantity += quantity;
    }

    /// <summary>
    /// Soft-deletes the product so historical orders keep their reference to it.
    /// </summary>
    public void Deactivate()
    {
        IsActive = false;
    }

    public bool IsLowStock() => StockQuantity <= ReorderLevel;
}
