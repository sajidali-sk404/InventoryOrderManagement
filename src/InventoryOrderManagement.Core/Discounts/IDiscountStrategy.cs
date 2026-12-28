namespace InventoryOrderManagement.Core.Discounts;

/// <summary>
/// Strategy for calculating an order discount. Different implementations can be swapped
/// by the order service without changing its core workflow.
/// </summary>
public interface IDiscountStrategy
{
    /// <summary>
    /// Returns the discount amount to subtract from the order subtotal.
    /// </summary>
    decimal CalculateDiscount(decimal subtotal, int totalQuantity);
}
