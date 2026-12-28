using FluentAssertions;
using InventoryOrderManagement.Core.Constants;
using InventoryOrderManagement.Core.DTOs.Products;
using InventoryOrderManagement.Core.Entities;
using InventoryOrderManagement.Core.Exceptions;
using InventoryOrderManagement.Core.Services;
using InventoryOrderManagement.Infrastructure.Repositories;
using InventoryOrderManagement.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace InventoryOrderManagement.Tests.Services;

public class ProductServiceStockTests
{
    [Fact]
    public async Task AdjustStockAsync_PositiveChange_IncreasesStockAndWritesMovement()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var product = await SeedProductAsync(database, stockQuantity: 10, reorderLevel: 3);
        var service = CreateService(database);
        var request = new AdjustStockRequest { Change = 15, Reason = "  Restock delivery  " };

        // Act
        var result = await service.AdjustStockAsync(product.Id, request);

        // Assert
        result.StockQuantity.Should().Be(25);
        var movement = await database.Context.StockMovements.AsNoTracking().SingleAsync();
        movement.ProductId.Should().Be(product.Id);
        movement.Change.Should().Be(15);
        movement.Reason.Should().Be("Restock delivery");
    }

    [Fact]
    public async Task AdjustStockAsync_NegativeChange_DecreasesStockAndWritesNegativeMovement()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var product = await SeedProductAsync(database, stockQuantity: 10, reorderLevel: 3);
        var service = CreateService(database);
        var request = new AdjustStockRequest { Change = -4, Reason = "Damaged items" };

        // Act
        var result = await service.AdjustStockAsync(product.Id, request);

        // Assert
        result.StockQuantity.Should().Be(6);
        var movement = await database.Context.StockMovements.AsNoTracking().SingleAsync();
        movement.Change.Should().Be(-4);
        movement.Reason.Should().Be("Damaged items");
    }

    [Fact]
    public async Task AdjustStockAsync_NegativeChangeExceedingStock_ThrowsAndWritesNoMovement()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var product = await SeedProductAsync(database, stockQuantity: 3, reorderLevel: 1);
        var service = CreateService(database);
        var request = new AdjustStockRequest { Change = -5, Reason = "Stock count correction" };

        // Act
        var act = () => service.AdjustStockAsync(product.Id, request);

        // Assert
        await act.Should().ThrowAsync<InsufficientStockException>();
        (await database.Context.Products.AsNoTracking().SingleAsync(item => item.Id == product.Id))
            .StockQuantity.Should().Be(3);
        (await database.Context.StockMovements.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task AdjustStockAsync_ZeroChange_ThrowsDomainException()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var product = await SeedProductAsync(database, stockQuantity: 10, reorderLevel: 3);
        var service = CreateService(database);

        // Act
        var act = () => service.AdjustStockAsync(product.Id, new AdjustStockRequest { Change = 0, Reason = "No-op" });

        // Assert
        await act.Should().ThrowAsync<DomainException>().WithMessage("*cannot be zero*");
    }

    [Fact]
    public async Task AdjustStockAsync_InactiveProduct_ThrowsNotFoundException()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var product = await SeedProductAsync(database, stockQuantity: 10, reorderLevel: 3);
        product.Deactivate();
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);

        // Act
        var act = () => service.AdjustStockAsync(product.Id, new AdjustStockRequest { Change = 1, Reason = "Restock" });

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    private static ProductService CreateService(TestDatabase database)
    {
        return new ProductService(
            new ProductRepository(database.Context),
            new CategoryRepository(database.Context),
            NullLogger<ProductService>.Instance);
    }

    private static async Task<Product> SeedProductAsync(TestDatabase database, int stockQuantity, int reorderLevel)
    {
        var category = new Category { Name = "Electronics" };
        var product = new Product
        {
            Name = "Wireless Mouse",
            Sku = "ELEC-001",
            Price = 29.99m,
            ReorderLevel = reorderLevel,
            Category = category
        };
        product.SetInitialStock(stockQuantity);

        database.Context.Products.Add(product);
        await database.Context.SaveChangesAsync();
        return product;
    }
}
