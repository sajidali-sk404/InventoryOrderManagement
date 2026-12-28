namespace InventoryOrderManagement.Core.Discounts;

/// <summary>
/// Gives 10% off the subtotal when the order contains at least 10 units in total.
/// </summary>
public sealed class BulkDiscount : IDiscountStrategy
{
    public const int MinimumQuantity = 10;
    public const decimal DiscountRate = 0.10m;

    public decimal CalculateDiscount(decimal subtotal, int totalQuantity)
    {
        if (totalQuantity < MinimumQuantity || subtotal <= 0m)
        {
            return 0m;
        }

        return Math.Round(subtotal * DiscountRate, 2, MidpointRounding.AwayFromZero);
    }
}
