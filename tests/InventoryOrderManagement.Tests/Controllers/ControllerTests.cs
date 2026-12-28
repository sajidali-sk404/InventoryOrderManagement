using FluentAssertions;
using InventoryOrderManagement.Api.Controllers;
using InventoryOrderManagement.Core.DTOs.Orders;
using InventoryOrderManagement.Core.DTOs.Products;
using InventoryOrderManagement.Core.DTOs.Reports;
using InventoryOrderManagement.Core.Enums;
using InventoryOrderManagement.Core.Exceptions;
using InventoryOrderManagement.Core.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace InventoryOrderManagement.Tests.Controllers;

public class ControllerTests
{
    [Fact]
    public async Task ProductsController_GetById_ExistingProduct_ReturnsOkWithProduct()
    {
        // Arrange
        var product = CreateProductDto(7);
        var service = new Mock<IProductService>();
        service.Setup(item => item.GetByIdAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);
        var controller = new ProductsController(service.Object);

        // Act
        var result = await controller.GetById(7, CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(200);
        okResult.Value.Should().Be(product);
    }

    [Fact]
    public async Task ProductsController_Create_ValidRequest_ReturnsCreatedAtAction()
    {
        // Arrange
        var product = CreateProductDto(12);
        var service = new Mock<IProductService>();
        service.Setup(item => item.CreateAsync(It.IsAny<CreateProductRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);
        var controller = new ProductsController(service.Object);
        var request = new CreateProductRequest
        {
            Name = "Wireless Mouse",
            Sku = "ELEC-001",
            Price = 20m,
            CategoryId = 1,
            StockQuantity = 10,
            ReorderLevel = 2
        };

        // Act
        var result = await controller.Create(request, CancellationToken.None);

        // Assert
        var createdResult = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        createdResult.StatusCode.Should().Be(201);
        createdResult.ActionName.Should().Be(nameof(ProductsController.GetById));
        createdResult.RouteValues!["id"].Should().Be(12);
        createdResult.Value.Should().Be(product);
    }

    [Fact]
    public async Task ProductsController_Delete_ExistingProduct_ReturnsNoContent()
    {
        // Arrange
        var service = new Mock<IProductService>();
        service.Setup(item => item.DeleteAsync(7, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var controller = new ProductsController(service.Object);

        // Act
        var result = await controller.Delete(7, CancellationToken.None);

        // Assert
        result.Should().BeOfType<NoContentResult>();
        service.Verify(item => item.DeleteAsync(7, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProductsController_Delete_MissingProduct_PropagatesNotFoundException()
    {
        // Arrange
        var service = new Mock<IProductService>();
        service.Setup(item => item.DeleteAsync(999, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotFoundException("Product", 999));
        var controller = new ProductsController(service.Object);

        // Act
        var act = () => controller.Delete(999, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task OrdersController_Create_ValidOrder_ReturnsCreatedAtActionWithOrder()
    {
        // Arrange
        var order = CreateOrderDto(3);
        var service = new Mock<IOrderService>();
        service.Setup(item => item.CreateAsync(It.IsAny<CreateOrderRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(order);
        var controller = new OrdersController(service.Object);
        var request = new CreateOrderRequest
        {
            CustomerId = 1,
            Items = [new OrderItemRequest { ProductId = 2, Quantity = 3 }]
        };

        // Act
        var result = await controller.Create(request, CancellationToken.None);

        // Assert
        var createdResult = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        createdResult.StatusCode.Should().Be(201);
        createdResult.ActionName.Should().Be(nameof(OrdersController.GetById));
        createdResult.RouteValues!["id"].Should().Be(3);
        createdResult.Value.Should().Be(order);
    }

    [Fact]
    public async Task OrdersController_GetById_MissingOrder_PropagatesNotFoundException()
    {
        // Arrange
        var service = new Mock<IOrderService>();
        service.Setup(item => item.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotFoundException("Order", 999));
        var controller = new OrdersController(service.Object);

        // Act
        var act = () => controller.GetById(999, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task OrdersController_Cancel_PendingOrder_ReturnsOkWithCancelledOrder()
    {
        // Arrange
        var order = CreateOrderDto(3) with { Status = OrderStatus.Cancelled };
        var service = new Mock<IOrderService>();
        service.Setup(item => item.CancelAsync(3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(order);
        var controller = new OrdersController(service.Object);

        // Act
        var result = await controller.Cancel(3, CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(200);
        okResult.Value.Should().Be(order);
    }

    [Fact]
    public async Task ReportsController_GetLowStock_ReturnsOkWithLowStockProducts()
    {
        // Arrange
        var products = new List<LowStockProductDto>
        {
            new() { ProductId = 1, Name = "USB-C Hub", Sku = "ELEC-003", StockQuantity = 8, ReorderLevel = 10 }
        };
        var service = new Mock<IReportService>();
        service.Setup(item => item.GetLowStockProductsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(products);
        var controller = new ReportsController(service.Object);

        // Act
        var result = await controller.GetLowStock(CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(200);
        okResult.Value.Should().BeSameAs(products);
    }

    [Fact]
    public async Task ReportsController_GetSalesSummary_ValidRange_ReturnsOkWithSummary()
    {
        // Arrange
        var summary = new SalesSummaryDto { TotalOrders = 2, TotalRevenue = 300m, AverageOrderValue = 150m };
        var service = new Mock<IReportService>();
        service.Setup(item => item.GetSalesSummaryAsync(
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(summary);
        var controller = new ReportsController(service.Object);
        var query = new SalesReportQuery
        {
            From = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            To = new DateTime(2026, 1, 31, 0, 0, 0, DateTimeKind.Utc)
        };

        // Act
        var result = await controller.GetSalesSummary(query, CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(200);
        okResult.Value.Should().Be(summary);
    }

    private static ProductDto CreateProductDto(int id)
    {
        return new ProductDto(
            id,
            "Wireless Mouse",
            "ELEC-001",
            null,
            20m,
            10,
            2,
            1,
            "Electronics",
            true,
            false,
            DateTime.UtcNow,
            null);
    }

    private static OrderDto CreateOrderDto(int id)
    {
        return new OrderDto(
            id,
            "ORD-20260101-ABCDEF12",
            1,
            "Ayesha Khan",
            DateTime.UtcNow,
            OrderStatus.Pending,
            20m,
            [new OrderItemDto(2, "Wireless Mouse", "ELEC-001", 1, 20m)]);
    }
}
