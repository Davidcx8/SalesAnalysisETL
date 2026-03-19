namespace SalesAnalysisETL.Domain.Entities.CSV;

public sealed record OrderCsvEntity(
    int OrderID,
    string CustomerID,
    DateTime OrderDate,
    string Status);
