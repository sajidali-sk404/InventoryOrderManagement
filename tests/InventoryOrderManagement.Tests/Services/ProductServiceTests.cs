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

public class ProductServiceTests
{
    [Fact]
    public async Task CreateAsync_ValidRequest_CreatesProductAndInitialStockMovement()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var category = await SeedCategoryAsync(database, "Electronics");
        var service = CreateService(database);
        var request = new CreateProductRequest
        {
            Name = "  Wireless Mouse  ",
            Sku = " elec-001 ",
            Description = "  Ergonomic mouse  ",
            Price = 29.99m,
            StockQuantity = 20,
            ReorderLevel = 5,
            CategoryId = category.Id
        };

        // Act
        var result = await service.CreateAsync(request);

        // Assert
        result.Id.Should().BeGreaterThan(0);
        result.Name.Should().Be("Wireless Mouse");
        result.Sku.Should().Be("ELEC-001");
        result.CategoryName.Should().Be("Electronics");
        result.StockQuantity.Should().Be(20);

        var movements = await database.Context.StockMovements.AsNoTracking().ToListAsync();
        movements.Should().ContainSingle();
        movements[0].ProductId.Should().Be(result.Id);
        movements[0].Change.Should().Be(20);
        movements[0].Reason.Should().Be(StockMovementReasons.InitialStock);
    }

    [Fact]
    public async Task CreateAsync_DuplicateSkuIgnoringCase_ThrowsConflictException()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var category = await SeedCategoryAsync(database, "Electronics");
        database.Context.Products.Add(CreateProduct(category, "Wireless Mouse", "ELEC-001", 29.99m, 20, 5));
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);
        var request = new CreateProductRequest
        {
            Name = "Another Mouse",
            Sku = " elec-001 ",
            Price = 19.99m,
            StockQuantity = 5,
            ReorderLevel = 2,
            CategoryId = category.Id
        };

        // Act
        var act = () => service.CreateAsync(request);

        // Assert
        await act.Should().ThrowAsync<ConflictException>().WithMessage("*ELEC-001*");
        (await database.Context.Products.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task CreateAsync_UnknownCategory_ThrowsDomainException()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database);
        var request = new CreateProductRequest
        {
            Name = "Wireless Mouse",
            Sku = "ELEC-001",
            Price = 29.99m,
            StockQuantity = 5,
            ReorderLevel = 2,
            CategoryId = 999
        };

        // Act
        var act = () => service.CreateAsync(request);

        // Assert
        await act.Should().ThrowAsync<DomainException>().WithMessage("*Category 999*");
    }

    [Fact]
    public async Task UpdateAsync_ExistingProduct_UpdatesDetailsAndKeepsStock()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var electronics = await SeedCategoryAsync(database, "Electronics");
        var furniture = await SeedCategoryAsync(database, "Furniture");
        var product = CreateProduct(electronics, "Mouse", "ELEC-001", 29.99m, 12, 5);
        database.Context.Products.Add(product);
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);
        var request = new UpdateProductRequest
        {
            Name = "Ergonomic Mouse",
            Sku = "elec-001",
            Description = "Updated description",
            Price = 34.50m,
            ReorderLevel = 4,
            CategoryId = furniture.Id
        };

        // Act
        var result = await service.UpdateAsync(product.Id, request);

        // Assert
        result.Name.Should().Be("Ergonomic Mouse");
        result.Price.Should().Be(34.50m);
        result.ReorderLevel.Should().Be(4);
        result.CategoryName.Should().Be("Furniture");
        result.StockQuantity.Should().Be(12);
    }

    [Fact]
    public async Task UpdateAsync_DuplicateSku_ThrowsConflictException()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var category = await SeedCategoryAsync(database, "Electronics");
        var mouse = CreateProduct(category, "Mouse", "ELEC-001", 29.99m, 10, 2);
        var keyboard = CreateProduct(category, "Keyboard", "ELEC-002", 89.99m, 10, 2);
        database.Context.Products.AddRange(mouse, keyboard);
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);
        var request = new UpdateProductRequest
        {
            Name = "Keyboard",
            Sku = "elec-001",
            Price = 89.99m,
            ReorderLevel = 2,
            CategoryId = category.Id
        };

        // Act
        var act = () => service.UpdateAsync(keyboard.Id, request);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task DeleteAsync_ExistingProduct_SoftDeletesAndHidesIt()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var category = await SeedCategoryAsync(database, "Electronics");
        var product = CreateProduct(category, "Mouse", "ELEC-001", 29.99m, 10, 2);
        database.Context.Products.Add(product);
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);

        // Act
        await service.DeleteAsync(product.Id);

        // Assert
        var stored = await database.Context.Products.AsNoTracking().SingleAsync(item => item.Id == product.Id);
        stored.IsActive.Should().BeFalse();
        var act = () => service.GetByIdAsync(product.Id);
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task GetAllAsync_WithSearchCategoryAndLowStockFilters_ExcludesInactiveProducts()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var electronics = await SeedCategoryAsync(database, "Electronics");
        var office = await SeedCategoryAsync(database, "Office Supplies");
        var lowStockMouse = CreateProduct(electronics, "Wireless Mouse", "ELEC-001", 29.99m, 2, 5);
        var keyboard = CreateProduct(electronics, "Mechanical Keyboard", "ELEC-002", 89.99m, 20, 5);
        var inactiveMouse = CreateProduct(electronics, "Old Mouse", "ELEC-003", 19.99m, 1, 5);
        inactiveMouse.Deactivate();
        var pens = CreateProduct(office, "Gel Pens", "OFF-001", 12.99m, 1, 10);
        database.Context.Products.AddRange(lowStockMouse, keyboard, inactiveMouse, pens);
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);

        // Act
        var result = await service.GetAllAsync(new ProductQueryParameters
        {
            Search = "mouse",
            CategoryId = electronics.Id,
            LowStockOnly = true
        });

        // Assert
        result.TotalCount.Should().Be(1);
        result.Items.Should().ContainSingle(product => product.Sku == "ELEC-001");
        result.Items[0].IsLowStock.Should().BeTrue();
    }

    [Fact]
    public async Task GetAllAsync_WithPaging_ReturnsRequestedPageAndTotalCount()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var category = await SeedCategoryAsync(database, "Office Supplies");
        database.Context.Products.AddRange(
            CreateProduct(category, "A4 Copy Paper", "OFF-001", 26.50m, 50, 10),
            CreateProduct(category, "Gel Ink Pens", "OFF-002", 12.99m, 50, 10),
            CreateProduct(category, "Heavy-Duty Stapler", "OFF-003", 17.25m, 50, 10));
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);

        // Act
        var result = await service.GetAllAsync(new ProductQueryParameters { Page = 2, PageSize = 2 });

        // Assert
        result.TotalCount.Should().Be(3);
        result.TotalPages.Should().Be(2);
        result.Page.Should().Be(2);
        result.Items.Should().ContainSingle(product => product.Sku == "OFF-003");
    }

    private static ProductService CreateService(TestDatabase database)
    {
        return new ProductService(
            new ProductRepository(database.Context),
            new CategoryRepository(database.Context),
            NullLogger<ProductService>.Instance);
    }

    private static async Task<Category> SeedCategoryAsync(TestDatabase database, string name)
    {
        var category = new Category { Name = name };
        database.Context.Categories.Add(category);
        await database.Context.SaveChangesAsync();
        return category;
    }

    private static Product CreateProduct(
        Category category,
        string name,
        string sku,
        decimal price,
        int stockQuantity,
        int reorderLevel)
    {
        var product = new Product
        {
            Name = name,
            Sku = sku,
            Price = price,
            ReorderLevel = reorderLevel,
            CategoryId = category.Id,
            Category = category
        };
        product.SetInitialStock(stockQuantity);
        return product;
    }
}
