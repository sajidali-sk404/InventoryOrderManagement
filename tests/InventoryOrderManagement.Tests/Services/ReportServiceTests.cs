using FluentAssertions;
using InventoryOrderManagement.Core.DTOs.Reports;
using InventoryOrderManagement.Core.Exceptions;
using InventoryOrderManagement.Core.Interfaces.Repositories;
using InventoryOrderManagement.Core.Services;
using Moq;

namespace InventoryOrderManagement.Tests.Services;

public class ReportServiceTests
{
    [Fact]
    public async Task GetLowStockProductsAsync_DelegatesToRepository()
    {
        // Arrange
        var products = new List<LowStockProductDto>
        {
            new() { ProductId = 1, Name = "USB-C Hub", Sku = "ELEC-003", StockQuantity = 8, ReorderLevel = 10 }
        };
        var repository = new Mock<IReportRepository>();
        repository.Setup(item => item.GetLowStockProductsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(products);
        var service = new ReportService(repository.Object);

        // Act
        var result = await service.GetLowStockProductsAsync();

        // Assert
        result.Should().ContainSingle();
        result[0].Sku.Should().Be("ELEC-003");
    }

    [Fact]
    public async Task GetSalesSummaryAsync_ValidRange_DelegatesFromAndToToRepository()
    {
        // Arrange
        var from = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var to = new DateTime(2026, 1, 31, 23, 59, 59, DateTimeKind.Utc);
        var summary = new SalesSummaryDto { TotalOrders = 3, TotalRevenue = 450m, AverageOrderValue = 150m };
        var repository = new Mock<IReportRepository>();
        repository.Setup(item => item.GetSalesSummaryAsync(from, to, It.IsAny<CancellationToken>()))
            .ReturnsAsync(summary);
        var service = new ReportService(repository.Object);

        // Act
        var result = await service.GetSalesSummaryAsync(from, to);

        // Assert
        result.Should().BeSameAs(summary);
        repository.Verify(item => item.GetSalesSummaryAsync(from, to, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetSalesSummaryAsync_FromAfterTo_ThrowsDomainException()
    {
        // Arrange
        var repository = new Mock<IReportRepository>(MockBehavior.Strict);
        var service = new ReportService(repository.Object);

        // Act
        var act = () => service.GetSalesSummaryAsync(
            new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        // Assert
        await act.Should().ThrowAsync<DomainException>().WithMessage("*'from'*'to'*");
        repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public async Task GetTopSellingProductsAsync_TopOutOfRange_ThrowsDomainException(int top)
    {
        // Arrange
        var repository = new Mock<IReportRepository>(MockBehavior.Strict);
        var service = new ReportService(repository.Object);

        // Act
        var act = () => service.GetTopSellingProductsAsync(top);

        // Assert
        await act.Should().ThrowAsync<DomainException>().WithMessage("*'top'*");
        repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetTopSellingProductsAsync_ValidTop_DelegatesToRepository()
    {
        // Arrange
        var products = new List<TopSellingProductDto>
        {
            new() { ProductId = 2, ProductName = "A4 Copy Paper", TotalQuantitySold = 25 }
        };
        var repository = new Mock<IReportRepository>();
        repository.Setup(item => item.GetTopSellingProductsAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(products);
        var service = new ReportService(repository.Object);

        // Act
        var result = await service.GetTopSellingProductsAsync(5);

        // Assert
        result.Should().ContainSingle();
        result[0].TotalQuantitySold.Should().Be(25);
    }
}
