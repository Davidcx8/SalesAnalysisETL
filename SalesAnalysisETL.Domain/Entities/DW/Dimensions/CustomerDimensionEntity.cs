namespace SalesAnalysisETL.Domain.Entities.DW.Dimensions;

public sealed record CustomerDimensionEntity(
    string CustomerID,
    string FirstName,
    string LastName,
    string FullName,
    string Email,
    string Phone,
    string City,
    string Country);
