namespace SalesAnalysisETL.Domain.Entities.DW.Facts;

public sealed record SalesFactEntity(
    int DateKey,
    string CustomerID,
    int ProductID,
    string StatusName,
    int OrderID,
    int Quantity,
    decimal UnitPrice,
    decimal TotalPrice,
    decimal Discount = 0m);
