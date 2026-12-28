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
