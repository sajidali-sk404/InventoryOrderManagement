using FluentAssertions;
using InventoryOrderManagement.Core.Entities;
using InventoryOrderManagement.Core.Exceptions;

namespace InventoryOrderManagement.Tests.Domain;

public class ProductTests
{
    [Fact]
    public void DecreaseStock_WhenEnoughStockAvailable_ReducesStockQuantity()
    {
        // Arrange
        var product = CreateProduct(stockQuantity: 20);

        // Act
        product.DecreaseStock(7);

        // Assert
        product.StockQuantity.Should().Be(13);
    }

    [Fact]
    public void DecreaseStock_WhenQuantityExceedsStock_ThrowsInsufficientStockException()
    {
        // Arrange
        var product = CreateProduct(stockQuantity: 5);

        // Act
        var act = () => product.DecreaseStock(6);

        // Assert
        var exception = act.Should().Throw<InsufficientStockException>().Which;
        exception.Requested.Should().Be(6);
        exception.Available.Should().Be(5);
        product.StockQuantity.Should().Be(5);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void DecreaseStock_WhenQuantityIsNotPositive_ThrowsDomainException(int quantity)
    {
        // Arrange
        var product = CreateProduct(stockQuantity: 10);

        // Act
        var act = () => product.DecreaseStock(quantity);

        // Assert
        act.Should().Throw<DomainException>();
        product.StockQuantity.Should().Be(10);
    }

    [Fact]
    public void IncreaseStock_WithPositiveQuantity_IncreasesStockQuantity()
    {
        // Arrange
        var product = CreateProduct(stockQuantity: 10);

        // Act
        product.IncreaseStock(15);

        // Assert
        product.StockQuantity.Should().Be(25);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void IncreaseStock_WhenQuantityIsNotPositive_ThrowsDomainException(int quantity)
    {
        // Arrange
        var product = CreateProduct(stockQuantity: 10);

        // Act
        var act = () => product.IncreaseStock(quantity);

        // Assert
        act.Should().Throw<DomainException>();
        product.StockQuantity.Should().Be(10);
    }

    private static Product CreateProduct(int stockQuantity)
    {
        var product = new Product
        {
            Name = "Test Product",
            Sku = "TEST-001",
            Price = 10m,
            ReorderLevel = 2
        };
        product.SetInitialStock(stockQuantity);
        return product;
    }
}
