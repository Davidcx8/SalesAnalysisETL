namespace SalesAnalysisETL.Domain.Entities.API;

public sealed record CustomerApiEntity(
    string CustomerID,
    string FirstName,
    string LastName,
    string Email,
    string Phone,
    string City,
    string Country);
