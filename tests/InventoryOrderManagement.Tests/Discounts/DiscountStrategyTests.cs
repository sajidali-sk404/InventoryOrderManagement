using FluentAssertions;
using InventoryOrderManagement.Core.Discounts;

namespace InventoryOrderManagement.Tests.Discounts;

public class DiscountStrategyTests
{
    [Fact]
    public void NoDiscount_CalculateDiscount_AlwaysReturnsZero()
    {
        // Arrange
        var strategy = new NoDiscount();

        // Act
        var discount = strategy.CalculateDiscount(1000m, 50);

        // Assert
        discount.Should().Be(0m);
    }

    [Fact]
    public void BulkDiscount_CalculateDiscount_AtMinimumQuantityReturnsTenPercent()
    {
        // Arrange
        var strategy = new BulkDiscount();

        // Act
        var discount = strategy.CalculateDiscount(500m, 10);

        // Assert
        discount.Should().Be(50m);
    }

    [Fact]
    public void BulkDiscount_CalculateDiscount_AboveMinimumQuantityReturnsTenPercent()
    {
        // Arrange
        var strategy = new BulkDiscount();

        // Act
        var discount = strategy.CalculateDiscount(1250.50m, 25);

        // Assert
        discount.Should().Be(125.05m);
    }

    [Fact]
    public void BulkDiscount_CalculateDiscount_BelowMinimumQuantityReturnsZero()
    {
        // Arrange
        var strategy = new BulkDiscount();

        // Act
        var discount = strategy.CalculateDiscount(500m, 9);

        // Assert
        discount.Should().Be(0m);
    }

    [Fact]
    public void BulkDiscount_CalculateDiscount_RoundsToTwoDecimalPlaces()
    {
        // Arrange
        var strategy = new BulkDiscount();

        // Act
        var discount = strategy.CalculateDiscount(99.95m, 10);

        // Assert
        discount.Should().Be(10.00m);
    }
}
