namespace SalesAnalysisETL.API.Data.Entities;

public sealed record ProductEntity(
    int ProductID,
    string ProductName,
    int CategoryID,
    string CategoryName,
    decimal Price,
    int Stock);
