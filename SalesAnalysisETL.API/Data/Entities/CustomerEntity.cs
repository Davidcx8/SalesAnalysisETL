namespace SalesAnalysisETL.API.Data.Entities;

public sealed record CustomerEntity(
    string CustomerID,
    string FirstName,
    string LastName,
    string Email,
    string Phone,
    string City,
    string Country);
