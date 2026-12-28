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
