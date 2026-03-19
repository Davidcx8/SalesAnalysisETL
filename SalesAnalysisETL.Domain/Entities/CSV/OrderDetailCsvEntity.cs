namespace SalesAnalysisETL.Domain.Entities.CSV;

public sealed record OrderDetailCsvEntity(
    int OrderID,
    int ProductID,
    int Quantity,
    decimal TotalPrice);
