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

public class OrderServiceQueryAndStatusTests
{
    [Fact]
    public async Task GetAllAsync_WithCombinedFilters_ReturnsMatchingOrdersAndMetadata()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var ayesha = await SeedCustomerAsync(database, "Ayesha Khan", "ayesha@example.com");
        var daniel = await SeedCustomerAsync(database, "Daniel Carter", "daniel@example.com");
        await SeedOrderAsync(database, "ORD-001", ayesha, new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc), OrderStatus.Pending, 100m);
        await SeedOrderAsync(database, "ORD-002", ayesha, new DateTime(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc), OrderStatus.Confirmed, 200m);
        await SeedOrderAsync(database, "ORD-003", daniel, new DateTime(2026, 2, 1, 10, 0, 0, DateTimeKind.Utc), OrderStatus.Pending, 300m);
        await SeedOrderAsync(database, "ORD-004", daniel, new DateTime(2026, 2, 10, 10, 0, 0, DateTimeKind.Utc), OrderStatus.Delivered, 400m);
        var service = CreateService(database);
        var query = new OrderQueryParameters
        {
            Status = OrderStatus.Pending,
            CustomerId = ayesha.Id,
            From = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            To = new DateTime(2026, 1, 31, 23, 59, 59, DateTimeKind.Utc)
        };

        // Act
        var result = await service.GetAllAsync(query);

        // Assert
        result.TotalCount.Should().Be(1);
        result.TotalPages.Should().Be(1);
        result.Items.Should().ContainSingle();
        result.Items[0].OrderNumber.Should().Be("ORD-001");
        result.Items[0].CustomerName.Should().Be("Ayesha Khan");
        result.Items[0].TotalAmount.Should().Be(100m);
    }

    [Fact]
    public async Task GetAllAsync_WithPaging_ReturnsNewestOrdersFirst()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var customer = await SeedCustomerAsync(database, "Ayesha Khan", "ayesha@example.com");
        await SeedOrderAsync(database, "ORD-001", customer, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), OrderStatus.Pending, 100m);
        await SeedOrderAsync(database, "ORD-002", customer, new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc), OrderStatus.Pending, 100m);
        await SeedOrderAsync(database, "ORD-003", customer, new DateTime(2026, 1, 3, 0, 0, 0, DateTimeKind.Utc), OrderStatus.Pending, 100m);
        await SeedOrderAsync(database, "ORD-004", customer, new DateTime(2026, 1, 4, 0, 0, 0, DateTimeKind.Utc), OrderStatus.Pending, 100m);
        var service = CreateService(database);

        // Act
        var result = await service.GetAllAsync(new OrderQueryParameters { Page = 2, PageSize = 2 });

        // Assert
        result.TotalCount.Should().Be(4);
        result.TotalPages.Should().Be(2);
        result.Items.Select(order => order.OrderNumber).Should().ContainInOrder("ORD-002", "ORD-001");
    }

    [Fact]
    public async Task GetByIdAsync_ExistingOrder_ReturnsOrderWithCustomerAndItems()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var customer = await SeedCustomerAsync(database, "Ayesha Khan", "ayesha@example.com");
        var category = new Category { Name = "Electronics" };
        var product = new Product
        {
            Name = "Wireless Mouse",
            Sku = "ELEC-001",
            Price = 25m,
            ReorderLevel = 2,
            Category = category
        };
        product.SetInitialStock(10);
        database.Context.Products.Add(product);
        await database.Context.SaveChangesAsync();

        var order = new Order
        {
            OrderNumber = "ORD-DETAIL-001",
            CustomerId = customer.Id,
            Customer = customer,
            OrderDate = new DateTime(2026, 3, 1, 12, 0, 0, DateTimeKind.Utc),
            Status = OrderStatus.Pending,
            TotalAmount = 50m,
            Items =
            [
                new OrderItem { ProductId = product.Id, Product = product, Quantity = 2, UnitPrice = 25m }
            ]
        };
        database.Context.Orders.Add(order);
        await database.Context.SaveChangesAsync();
        database.Context.ChangeTracker.Clear();
        var service = CreateService(database);

        // Act
        var result = await service.GetByIdAsync(order.Id);

        // Assert
        result.OrderNumber.Should().Be("ORD-DETAIL-001");
        result.CustomerName.Should().Be("Ayesha Khan");
        result.Items.Should().ContainSingle();
        result.Items[0].ProductName.Should().Be("Wireless Mouse");
        result.Items[0].Quantity.Should().Be(2);
        result.Items[0].LineTotal.Should().Be(50m);
    }

    [Fact]
    public async Task GetByIdAsync_WhenOrderDoesNotExist_ThrowsNotFoundException()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database);

        // Act
        var act = () => service.GetByIdAsync(999);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Theory]
    [InlineData(OrderStatus.Pending, OrderStatus.Confirmed)]
    [InlineData(OrderStatus.Confirmed, OrderStatus.Shipped)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Delivered)]
    public async Task UpdateStatusAsync_ValidForwardTransition_UpdatesStatus(OrderStatus currentStatus, OrderStatus newStatus)
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var customer = await SeedCustomerAsync(database, "Ayesha Khan", "ayesha@example.com");
        var order = await SeedOrderAsync(database, "ORD-STATUS-001", customer, DateTime.UtcNow, currentStatus, 100m);
        var service = CreateService(database);

        // Act
        var result = await service.UpdateStatusAsync(order.Id, newStatus);

        // Assert
        result.Status.Should().Be(newStatus);
        var storedOrder = await database.Context.Orders.AsNoTracking().SingleAsync(item => item.Id == order.Id);
        storedOrder.Status.Should().Be(newStatus);
    }

    [Theory]
    [InlineData(OrderStatus.Pending, OrderStatus.Shipped)]
    [InlineData(OrderStatus.Pending, OrderStatus.Delivered)]
    [InlineData(OrderStatus.Confirmed, OrderStatus.Delivered)]
    [InlineData(OrderStatus.Confirmed, OrderStatus.Pending)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Confirmed)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Pending)]
    public async Task UpdateStatusAsync_InvalidJumpOrBackwardTransition_ThrowsConflictException(
        OrderStatus currentStatus,
        OrderStatus newStatus)
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var customer = await SeedCustomerAsync(database, "Ayesha Khan", "ayesha@example.com");
        var order = await SeedOrderAsync(database, "ORD-STATUS-002", customer, DateTime.UtcNow, currentStatus, 100m);
        var service = CreateService(database);

        // Act
        var act = () => service.UpdateStatusAsync(order.Id, newStatus);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
        (await database.Context.Orders.AsNoTracking().SingleAsync(item => item.Id == order.Id))
            .Status.Should().Be(currentStatus);
    }

    [Fact]
    public async Task UpdateStatusAsync_CancelledTarget_ThrowsConflictAndKeepsOrderPending()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var customer = await SeedCustomerAsync(database, "Ayesha Khan", "ayesha@example.com");
        var order = await SeedOrderAsync(database, "ORD-STATUS-003", customer, DateTime.UtcNow, OrderStatus.Pending, 100m);
        var service = CreateService(database);

        // Act
        var act = () => service.UpdateStatusAsync(order.Id, OrderStatus.Cancelled);

        // Assert
        await act.Should().ThrowAsync<ConflictException>().WithMessage("*cancel endpoint*");
        (await database.Context.Orders.AsNoTracking().SingleAsync(item => item.Id == order.Id))
            .Status.Should().Be(OrderStatus.Pending);
    }

    [Theory]
    [InlineData(OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Delivered)]
    public async Task UpdateStatusAsync_TerminalOrder_ThrowsConflictException(OrderStatus terminalStatus)
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var customer = await SeedCustomerAsync(database, "Ayesha Khan", "ayesha@example.com");
        var order = await SeedOrderAsync(database, "ORD-STATUS-004", customer, DateTime.UtcNow, terminalStatus, 100m);
        var service = CreateService(database);

        // Act
        var act = () => service.UpdateStatusAsync(order.Id, OrderStatus.Confirmed);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task UpdateStatusAsync_WhenOrderDoesNotExist_ThrowsNotFoundException()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database);

        // Act
        var act = () => service.UpdateStatusAsync(999, OrderStatus.Confirmed);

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

    private static async Task<Customer> SeedCustomerAsync(TestDatabase database, string name, string email)
    {
        var customer = new Customer { FullName = name, Email = email };
        database.Context.Customers.Add(customer);
        await database.Context.SaveChangesAsync();
        return customer;
    }

    private static async Task<Order> SeedOrderAsync(
        TestDatabase database,
        string orderNumber,
        Customer customer,
        DateTime orderDate,
        OrderStatus status,
        decimal totalAmount)
    {
        var order = new Order
        {
            OrderNumber = orderNumber,
            CustomerId = customer.Id,
            OrderDate = orderDate,
            Status = status,
            TotalAmount = totalAmount
        };
        database.Context.Orders.Add(order);
        await database.Context.SaveChangesAsync();
        return order;
    }
}
