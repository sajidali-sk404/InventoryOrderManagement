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

public class OrderServiceCancelTests
{
    [Fact]
    public async Task CancelAsync_PendingOrder_RestoresStockAndWritesReversalMovements()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var (customer, mouse, keyboard) = await SeedOrderDependenciesAsync(database);
        var service = CreateService(database);
        var order = await CreateOrderAsync(service, customer.Id, mouse.Id, keyboard.Id);
        var stockBeforeCancelMouse = await GetStockAsync(database, mouse.Id);
        var stockBeforeCancelKeyboard = await GetStockAsync(database, keyboard.Id);

        // Act
        var result = await service.CancelAsync(order.Id);

        // Assert
        result.Status.Should().Be(OrderStatus.Cancelled);
        (await GetStockAsync(database, mouse.Id)).Should().Be(15);
        (await GetStockAsync(database, keyboard.Id)).Should().Be(8);
        stockBeforeCancelMouse.Should().Be(11);
        stockBeforeCancelKeyboard.Should().Be(5);

        var storedOrder = await database.Context.Orders.AsNoTracking().SingleAsync(item => item.Id == order.Id);
        storedOrder.Status.Should().Be(OrderStatus.Cancelled);

        var movements = await database.Context.StockMovements.AsNoTracking().OrderBy(movement => movement.Id).ToListAsync();
        movements.Should().HaveCount(4);
        movements.Should().ContainSingle(movement => movement.ProductId == mouse.Id && movement.Change == 4);
        movements.Should().ContainSingle(movement => movement.ProductId == keyboard.Id && movement.Change == 3);
        movements.Where(movement => movement.Change > 0)
            .Should().OnlyContain(movement => movement.Reason.Contains("cancelled") && movement.Reason.Contains(order.OrderNumber));
    }

    [Fact]
    public async Task CancelAsync_ConfirmedOrder_RestoresStock()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var (customer, mouse, _) = await SeedOrderDependenciesAsync(database);
        var service = CreateService(database);
        var order = await CreateOrderAsync(service, customer.Id, mouse.Id);
        await service.UpdateStatusAsync(order.Id, OrderStatus.Confirmed);

        // Act
        var result = await service.CancelAsync(order.Id);

        // Assert
        result.Status.Should().Be(OrderStatus.Cancelled);
        (await GetStockAsync(database, mouse.Id)).Should().Be(15);
    }

    [Theory]
    [InlineData(OrderStatus.Shipped)]
    [InlineData(OrderStatus.Delivered)]
    public async Task CancelAsync_ShippedOrDeliveredOrder_ThrowsConflictAndKeepsStock(OrderStatus status)
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var (customer, mouse, _) = await SeedOrderDependenciesAsync(database);
        var service = CreateService(database);
        var order = await CreateOrderAsync(service, customer.Id, mouse.Id);
        await service.UpdateStatusAsync(order.Id, OrderStatus.Confirmed);
        await service.UpdateStatusAsync(order.Id, OrderStatus.Shipped);
        if (status == OrderStatus.Delivered)
        {
            await service.UpdateStatusAsync(order.Id, OrderStatus.Delivered);
        }

        // Act
        var act = () => service.CancelAsync(order.Id);

        // Assert
        await act.Should().ThrowAsync<ConflictException>().WithMessage("*cannot be cancelled*");
        (await GetStockAsync(database, mouse.Id)).Should().Be(11);
        (await database.Context.Orders.AsNoTracking().SingleAsync(item => item.Id == order.Id))
            .Status.Should().Be(status);
    }

    [Fact]
    public async Task CancelAsync_AlreadyCancelledOrder_ThrowsConflictWithoutRestoringStockTwice()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var (customer, mouse, _) = await SeedOrderDependenciesAsync(database);
        var service = CreateService(database);
        var order = await CreateOrderAsync(service, customer.Id, mouse.Id);
        await service.CancelAsync(order.Id);

        // Act
        var act = () => service.CancelAsync(order.Id);

        // Assert
        await act.Should().ThrowAsync<ConflictException>().WithMessage("*already cancelled*");
        (await GetStockAsync(database, mouse.Id)).Should().Be(15);
        (await database.Context.StockMovements.CountAsync()).Should().Be(2);
    }

    [Fact]
    public async Task CancelAsync_WhenOrderDoesNotExist_ThrowsNotFoundException()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database);

        // Act
        var act = () => service.CancelAsync(999);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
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

    private static Task<OrderDto> CreateOrderAsync(
        OrderService service,
        int customerId,
        int firstProductId,
        int? secondProductId = null)
    {
        var items = new List<OrderItemRequest>
        {
            new() { ProductId = firstProductId, Quantity = 4 }
        };

        if (secondProductId.HasValue)
        {
            items.Add(new OrderItemRequest { ProductId = secondProductId.Value, Quantity = 3 });
        }

        return service.CreateAsync(new CreateOrderRequest
        {
            CustomerId = customerId,
            Items = items
        });
    }

    private static async Task<(Customer Customer, Product Mouse, Product Keyboard)> SeedOrderDependenciesAsync(
        TestDatabase database)
    {
        var customer = new Customer { FullName = "Ayesha Khan", Email = "ayesha.khan@example.com" };
        var category = new Category { Name = "Electronics" };

        var mouse = new Product
        {
            Name = "Wireless Mouse",
            Sku = "ELEC-001",
            Price = 20m,
            ReorderLevel = 2,
            Category = category
        };
        mouse.SetInitialStock(15);

        var keyboard = new Product
        {
            Name = "Keyboard",
            Sku = "ELEC-002",
            Price = 50m,
            ReorderLevel = 2,
            Category = category
        };
        keyboard.SetInitialStock(8);

        database.Context.Customers.Add(customer);
        database.Context.Products.AddRange(mouse, keyboard);
        await database.Context.SaveChangesAsync();

        return (customer, mouse, keyboard);
    }

    private static async Task<int> GetStockAsync(TestDatabase database, int productId)
    {
        return (await database.Context.Products.AsNoTracking().SingleAsync(product => product.Id == productId))
            .StockQuantity;
    }
}
