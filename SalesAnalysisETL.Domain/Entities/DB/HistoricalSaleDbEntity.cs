namespace SalesAnalysisETL.Domain.Entities.DB;

public sealed record HistoricalSaleDbEntity(
    int OrderID,
    string CustomerID,
    DateTime OrderDate,
    string Status,
    int ProductID,
    int Quantity,
    decimal UnitPrice,
    decimal TotalPrice);
