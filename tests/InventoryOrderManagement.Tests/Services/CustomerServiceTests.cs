using FluentAssertions;
using InventoryOrderManagement.Core.DTOs.Customers;
using InventoryOrderManagement.Core.Entities;
using InventoryOrderManagement.Core.Enums;
using InventoryOrderManagement.Core.Exceptions;
using InventoryOrderManagement.Core.Services;
using InventoryOrderManagement.Infrastructure.Repositories;
using InventoryOrderManagement.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace InventoryOrderManagement.Tests.Services;

public class CustomerServiceTests
{
    [Fact]
    public async Task GetAllAsync_WhenCustomersExist_ReturnsCustomersOrderedByFullName()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        database.Context.Customers.AddRange(
            new Customer { FullName = "Sofia Martinez", Email = "sofia@example.com" },
            new Customer { FullName = "Ayesha Khan", Email = "ayesha@example.com" });
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);

        // Act
        var result = await service.GetAllAsync();

        // Assert
        result.Select(customer => customer.FullName).Should().ContainInOrder("Ayesha Khan", "Sofia Martinez");
    }

    [Fact]
    public async Task GetByIdAsync_WhenCustomerDoesNotExist_ThrowsNotFoundException()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database);

        // Act
        var act = () => service.GetByIdAsync(123);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_NormalizesFieldsAndPersistsCustomer()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database);
        var request = new CreateCustomerRequest
        {
            FullName = "  Ayesha Khan  ",
            Email = "  Ayesha.Khan@Example.COM ",
            Phone = "  +92-300-5550101  ",
            Address = "  12 Garden Avenue, Lahore  "
        };

        // Act
        var result = await service.CreateAsync(request);

        // Assert
        result.Id.Should().BeGreaterThan(0);
        result.FullName.Should().Be("Ayesha Khan");
        result.Email.Should().Be("ayesha.khan@example.com");
        result.Phone.Should().Be("+92-300-5550101");
        (await database.Context.Customers.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task CreateAsync_DuplicateEmailIgnoringCase_ThrowsConflictException()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        database.Context.Customers.Add(new Customer { FullName = "Ayesha Khan", Email = "ayesha@example.com" });
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);
        var request = new CreateCustomerRequest { FullName = "Another Person", Email = "AYESHA@example.com" };

        // Act
        var act = () => service.CreateAsync(request);

        // Assert
        await act.Should().ThrowAsync<ConflictException>().WithMessage("*already exists*");
    }

    [Fact]
    public async Task UpdateAsync_ExistingCustomer_UpdatesFields()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var customer = new Customer { FullName = "Old Name", Email = "old@example.com" };
        database.Context.Customers.Add(customer);
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);
        var request = new UpdateCustomerRequest
        {
            FullName = "New Name",
            Email = "new@example.com",
            Phone = "+1-555-0100",
            Address = "New address"
        };

        // Act
        var result = await service.UpdateAsync(customer.Id, request);

        // Assert
        result.FullName.Should().Be("New Name");
        result.Email.Should().Be("new@example.com");
        result.Phone.Should().Be("+1-555-0100");
        (await database.Context.Customers.AsNoTracking().SingleAsync(item => item.Id == customer.Id))
            .Email.Should().Be("new@example.com");
    }

    [Fact]
    public async Task UpdateAsync_DuplicateEmail_ThrowsConflictException()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        database.Context.Customers.AddRange(
            new Customer { FullName = "First", Email = "first@example.com" },
            new Customer { FullName = "Second", Email = "second@example.com" });
        await database.Context.SaveChangesAsync();
        var second = await database.Context.Customers.SingleAsync(item => item.FullName == "Second");
        var service = CreateService(database);
        var request = new UpdateCustomerRequest { FullName = "Second", Email = "FIRST@example.com" };

        // Act
        var act = () => service.UpdateAsync(second.Id, request);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task DeleteAsync_WhenCustomerHasOrders_ThrowsConflictException()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var customer = new Customer { FullName = "Ayesha Khan", Email = "ayesha@example.com" };
        var order = new Order
        {
            OrderNumber = "ORD-TEST-001",
            Customer = customer,
            Status = OrderStatus.Pending,
            OrderDate = DateTime.UtcNow,
            TotalAmount = 100m
        };
        database.Context.Orders.Add(order);
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);

        // Act
        var act = () => service.DeleteAsync(customer.Id);

        // Assert
        await act.Should().ThrowAsync<ConflictException>().WithMessage("*existing orders*");
        (await database.Context.Customers.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task DeleteAsync_WhenCustomerHasNoOrders_RemovesCustomer()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var customer = new Customer { FullName = "Ayesha Khan", Email = "ayesha@example.com" };
        database.Context.Customers.Add(customer);
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);

        // Act
        await service.DeleteAsync(customer.Id);

        // Assert
        (await database.Context.Customers.CountAsync()).Should().Be(0);
    }

    private static CustomerService CreateService(TestDatabase database)
    {
        return new CustomerService(new CustomerRepository(database.Context));
    }
}
