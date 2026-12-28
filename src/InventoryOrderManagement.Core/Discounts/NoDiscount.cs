namespace InventoryOrderManagement.Core.Discounts;

/// <summary>
/// Discount strategy used for small orders: no reduction is applied.
/// </summary>
public sealed class NoDiscount : IDiscountStrategy
{
    public decimal CalculateDiscount(decimal subtotal, int totalQuantity)
    {
        return 0m;
    }
}
