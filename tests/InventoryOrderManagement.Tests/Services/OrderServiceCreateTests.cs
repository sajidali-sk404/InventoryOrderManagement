using FluentAssertions;
using InventoryOrderManagement.Core.DTOs.Orders;
using InventoryOrderManagement.Core.Entities;
using InventoryOrderManagement.Core.Enums;
using InventoryOrderManagement.Core.Exceptions;
using InventoryOrderManagement.Core.Services;
using InventoryOrderManagement.Infrastructure.Repositories;
using InventoryOrderManagement.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace InventoryOrderManagement.Tests.Services;

public class OrderServiceCreateTests
{
    [Fact]
    public async Task CreateAsync_ValidOrderUnderTenUnits_CreatesPendingOrderWithoutDiscount()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var customer = await SeedCustomerAsync(database);
        var category = await SeedCategoryAsync(database);
        var mouse = CreateProduct(category, "Wireless Mouse", "ELEC-001", 20m, 10);
        var cable = CreateProduct(category, "USB Cable", "ELEC-002", 5m, 10);
        database.Context.Products.AddRange(mouse, cable);
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);
        var request = new CreateOrderRequest
        {
            CustomerId = customer.Id,
            Items =
            [
                new OrderItemRequest { ProductId = mouse.Id, Quantity = 3 },
                new OrderItemRequest { ProductId = cable.Id, Quantity = 4 }
            ]
        };

        // Act
        var result = await service.CreateAsync(request);

        // Assert
        result.Id.Should().BeGreaterThan(0);
        result.OrderNumber.Should().StartWith("ORD-");
        result.Status.Should().Be(OrderStatus.Pending);
        result.CustomerName.Should().Be("Ayesha Khan");
        result.TotalAmount.Should().Be(80m);
        result.Items.Should().HaveCount(2);
        result.Items.Should().Contain(item => item.Sku == "ELEC-001" && item.UnitPrice == 20m && item.LineTotal == 60m);

        var storedOrder = await database.Context.Orders.AsNoTracking().SingleAsync();
        storedOrder.TotalAmount.Should().Be(80m);
        storedOrder.Status.Should().Be(OrderStatus.Pending);
    }

    [Fact]
    public async Task CreateAsync_OrderWithTenUnits_AppliesBulkDiscount()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var customer = await SeedCustomerAsync(database);
        var category = await SeedCategoryAsync(database);
        var paper = CreateProduct(category, "A4 Copy Paper", "OFF-001", 20m, 20);
        database.Context.Products.Add(paper);
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);
        var request = new CreateOrderRequest
        {
            CustomerId = customer.Id,
            Items = [new OrderItemRequest { ProductId = paper.Id, Quantity = 10 }]
        };

        // Act
        var result = await service.CreateAsync(request);

        // Assert
        result.TotalAmount.Should().Be(180m);
        result.Items.Should().ContainSingle(item => item.UnitPrice == 20m && item.Quantity == 10);
    }

    [Fact]
    public async Task CreateAsync_MixedQuantitiesTotallingTen_AppliesBulkDiscountToWholeSubtotal()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var customer = await SeedCustomerAsync(database);
        var category = await SeedCategoryAsync(database);
        var first = CreateProduct(category, "First", "SKU-001", 10m, 20);
        var second = CreateProduct(category, "Second", "SKU-002", 25m, 20);
        database.Context.Products.AddRange(first, second);
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);
        var request = new CreateOrderRequest
        {
            CustomerId = customer.Id,
            Items =
            [
                new OrderItemRequest { ProductId = first.Id, Quantity = 6 },
                new OrderItemRequest { ProductId = second.Id, Quantity = 4 }
            ]
        };

        // Act
        var result = await service.CreateAsync(request);

        // Assert
        // Subtotal = (6 * 10) + (4 * 25) = 160; 10% discount = 16; total = 144.
        result.TotalAmount.Should().Be(144m);
    }

    [Fact]
    public async Task CreateAsync_ValidOrder_DecreasesStockAndWritesStockMovementPerItem()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var customer = await SeedCustomerAsync(database);
        var category = await SeedCategoryAsync(database);
        var mouse = CreateProduct(category, "Wireless Mouse", "ELEC-001", 20m, 15);
        var keyboard = CreateProduct(category, "Keyboard", "ELEC-002", 50m, 8);
        database.Context.Products.AddRange(mouse, keyboard);
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);
        var request = new CreateOrderRequest
        {
            CustomerId = customer.Id,
            Items =
            [
                new OrderItemRequest { ProductId = mouse.Id, Quantity = 4 },
                new OrderItemRequest { ProductId = keyboard.Id, Quantity = 3 }
            ]
        };

        // Act
        var result = await service.CreateAsync(request);

        // Assert
        var storedMouse = await database.Context.Products.AsNoTracking().SingleAsync(product => product.Id == mouse.Id);
        var storedKeyboard = await database.Context.Products.AsNoTracking().SingleAsync(product => product.Id == keyboard.Id);
        storedMouse.StockQuantity.Should().Be(11);
        storedKeyboard.StockQuantity.Should().Be(5);

        var movements = await database.Context.StockMovements.AsNoTracking().OrderBy(movement => movement.Id).ToListAsync();
        movements.Should().HaveCount(2);
        movements.Should().ContainSingle(movement => movement.ProductId == mouse.Id && movement.Change == -4);
        movements.Should().ContainSingle(movement => movement.ProductId == keyboard.Id && movement.Change == -3);
        movements.Should().OnlyContain(movement => movement.Reason.Contains(result.OrderNumber));
    }

    [Fact]
    public async Task CreateAsync_InsufficientStock_ThrowsAndLeavesDatabaseUnchanged()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var customer = await SeedCustomerAsync(database);
        var category = await SeedCategoryAsync(database);
        var mouse = CreateProduct(category, "Wireless Mouse", "ELEC-001", 20m, 3);
        database.Context.Products.Add(mouse);
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);
        var request = new CreateOrderRequest
        {
            CustomerId = customer.Id,
            Items = [new OrderItemRequest { ProductId = mouse.Id, Quantity = 4 }]
        };

        // Act
        var act = () => service.CreateAsync(request);

        // Assert
        await act.Should().ThrowAsync<InsufficientStockException>();
        (await database.Context.Products.AsNoTracking().SingleAsync(product => product.Id == mouse.Id))
            .StockQuantity.Should().Be(3);
        (await database.Context.Orders.CountAsync()).Should().Be(0);
        (await database.Context.StockMovements.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task CreateAsync_InactiveProduct_ThrowsDomainException()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var customer = await SeedCustomerAsync(database);
        var category = await SeedCategoryAsync(database);
        var mouse = CreateProduct(category, "Wireless Mouse", "ELEC-001", 20m, 10);
        mouse.Deactivate();
        database.Context.Products.Add(mouse);
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);
        var request = new CreateOrderRequest
        {
            CustomerId = customer.Id,
            Items = [new OrderItemRequest { ProductId = mouse.Id, Quantity = 1 }]
        };

        // Act
        var act = () => service.CreateAsync(request);

        // Assert
        await act.Should().ThrowAsync<DomainException>().WithMessage("*inactive*");
        (await database.Context.Orders.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task CreateAsync_UnknownProduct_ThrowsDomainException()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var customer = await SeedCustomerAsync(database);
        var service = CreateService(database);
        var request = new CreateOrderRequest
        {
            CustomerId = customer.Id,
            Items = [new OrderItemRequest { ProductId = 999, Quantity = 1 }]
        };

        // Act
        var act = () => service.CreateAsync(request);

        // Assert
        await act.Should().ThrowAsync<DomainException>().WithMessage("*Product 999*");
        (await database.Context.Orders.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task CreateAsync_UnknownCustomer_ThrowsDomainException()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var category = await SeedCategoryAsync(database);
        var mouse = CreateProduct(category, "Wireless Mouse", "ELEC-001", 20m, 10);
        database.Context.Products.Add(mouse);
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);
        var request = new CreateOrderRequest
        {
            CustomerId = 999,
            Items = [new OrderItemRequest { ProductId = mouse.Id, Quantity = 1 }]
        };

        // Act
        var act = () => service.CreateAsync(request);

        // Assert
        await act.Should().ThrowAsync<DomainException>().WithMessage("*Customer 999*");
    }

    [Fact]
    public async Task CreateAsync_DuplicateProductLines_ThrowsDomainException()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var customer = await SeedCustomerAsync(database);
        var category = await SeedCategoryAsync(database);
        var mouse = CreateProduct(category, "Wireless Mouse", "ELEC-001", 20m, 10);
        database.Context.Products.Add(mouse);
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);
        var request = new CreateOrderRequest
        {
            CustomerId = customer.Id,
            Items =
            [
                new OrderItemRequest { ProductId = mouse.Id, Quantity = 1 },
                new OrderItemRequest { ProductId = mouse.Id, Quantity = 2 }
            ]
        };

        // Act
        var act = () => service.CreateAsync(request);

        // Assert
        await act.Should().ThrowAsync<DomainException>().WithMessage("*more than once*");
    }

    [Fact]
    public async Task CreateAsync_WhenLaterItemFailsValidation_DoesNotChangeEarlierItemStock()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var customer = await SeedCustomerAsync(database);
        var category = await SeedCategoryAsync(database);
        var mouse = CreateProduct(category, "Wireless Mouse", "ELEC-001", 20m, 10);
        var keyboard = CreateProduct(category, "Keyboard", "ELEC-002", 50m, 1);
        database.Context.Products.AddRange(mouse, keyboard);
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);
        var request = new CreateOrderRequest
        {
            CustomerId = customer.Id,
            Items =
            [
                new OrderItemRequest { ProductId = mouse.Id, Quantity = 5 },
                new OrderItemRequest { ProductId = keyboard.Id, Quantity = 2 }
            ]
        };

        // Act
        var act = () => service.CreateAsync(request);

        // Assert
        await act.Should().ThrowAsync<InsufficientStockException>();
        (await database.Context.Products.AsNoTracking().SingleAsync(product => product.Id == mouse.Id))
            .StockQuantity.Should().Be(10);
        (await database.Context.Orders.CountAsync()).Should().Be(0);
        (await database.Context.OrderItems.CountAsync()).Should().Be(0);
        (await database.Context.StockMovements.CountAsync()).Should().Be(0);
    }

    private static OrderService CreateService(TestDatabase database)
    {
        var context = database.Context;
        return new OrderService(
            new OrderRepository(context),
            new ProductRepository(context),
            new CustomerRepository(context),
            new UnitOfWork(context),
            NullLogger<OrderService>.Instance);
    }

    private static async Task<Customer> SeedCustomerAsync(TestDatabase database)
    {
        var customer = new Customer
        {
            FullName = "Ayesha Khan",
            Email = "ayesha.khan@example.com"
        };
        database.Context.Customers.Add(customer);
        await database.Context.SaveChangesAsync();
        return customer;
    }

    private static async Task<Category> SeedCategoryAsync(TestDatabase database)
    {
        var category = new Category { Name = "Electronics" };
        database.Context.Categories.Add(category);
        await database.Context.SaveChangesAsync();
        return category;
    }

    private static Product CreateProduct(
        Category category,
        string name,
        string sku,
        decimal price,
        int stockQuantity)
    {
        var product = new Product
        {
            Name = name,
            Sku = sku,
            Price = price,
            ReorderLevel = 2,
            CategoryId = category.Id,
            Category = category
        };
        product.SetInitialStock(stockQuantity);
        return product;
    }
}
