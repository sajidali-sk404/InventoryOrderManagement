using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryOrderManagement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddReportStoredProcedures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE OR ALTER PROCEDURE dbo.sp_GetLowStockProducts
                AS
                BEGIN
                    SET NOCOUNT ON;

                    SELECT
                        p.Id AS ProductId,
                        p.Name,
                        p.Sku,
                        c.Name AS CategoryName,
                        p.StockQuantity,
                        p.ReorderLevel
                    FROM dbo.Products AS p
                    INNER JOIN dbo.Categories AS c ON c.Id = p.CategoryId
                    WHERE p.IsActive = 1
                      AND p.StockQuantity <= p.ReorderLevel
                    ORDER BY p.Name;
                END;
                """);

            migrationBuilder.Sql("""
                CREATE OR ALTER PROCEDURE dbo.sp_GetSalesSummary
                    @From datetime2,
                    @To datetime2
                AS
                BEGIN
                    SET NOCOUNT ON;

                    SELECT
                        COUNT(*) AS TotalOrders,
                        CAST(ISNULL(SUM(o.TotalAmount), 0) AS decimal(18, 2)) AS TotalRevenue,
                        CAST(ISNULL(AVG(o.TotalAmount), 0) AS decimal(18, 2)) AS AverageOrderValue
                    FROM dbo.Orders AS o
                    WHERE o.Status <> N'Cancelled'
                      AND o.OrderDate >= @From
                      AND o.OrderDate <= @To;
                END;
                """);

            migrationBuilder.Sql("""
                CREATE OR ALTER PROCEDURE dbo.sp_GetTopSellingProducts
                    @Top int
                AS
                BEGIN
                    SET NOCOUNT ON;

                    SELECT TOP (@Top)
                        p.Id AS ProductId,
                        p.Name AS ProductName,
                        CAST(SUM(oi.Quantity) AS int) AS TotalQuantitySold
                    FROM dbo.OrderItems AS oi
                    INNER JOIN dbo.Products AS p ON p.Id = oi.ProductId
                    INNER JOIN dbo.Orders AS o ON o.Id = oi.OrderId
                    WHERE o.Status <> N'Cancelled'
                    GROUP BY p.Id, p.Name
                    ORDER BY SUM(oi.Quantity) DESC, p.Name ASC;
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS [dbo].[sp_GetTopSellingProducts];");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS [dbo].[sp_GetSalesSummary];");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS [dbo].[sp_GetLowStockProducts];");
        }
    }
}
