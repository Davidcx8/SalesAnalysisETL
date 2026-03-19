namespace SalesAnalysisETL.Domain.Entities.API;

public sealed record ProductApiEntity(
    int ProductID,
    string ProductName,
    int CategoryID,
    string CategoryName,
    decimal Price,
    int Stock);
