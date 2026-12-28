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
