namespace SalesAnalysisETL.Domain.Entities.DW.Dimensions;

public sealed record ProductDimensionEntity(
    int ProductID,
    string ProductName,
    int CategoryID,
    string CategoryName,
    decimal Price);
