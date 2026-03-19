using Microsoft.Data.SqlClient;
using SalesAnalysisETL.API.Data.Entities;
using SalesAnalysisETL.API.Data.Interface;

namespace SalesAnalysisETL.API.Data.Repository;

public sealed class CustomerRepository : ICustomerRepository
{
    private readonly string _connectionString;

    public CustomerRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("SalesAnalysisSystemDB")
            ?? throw new InvalidOperationException("ConnectionStrings:SalesAnalysisSystemDB es obligatorio.");
    }

    public async Task<IReadOnlyCollection<CustomerEntity>> GetCustomersAsync(CancellationToken cancellationToken)
    {
        const string sql = @"
SELECT CustomerID, FirstName, LastName, Email, Phone, City, Country
FROM Customers;";

        var results = new List<CustomerEntity>();

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(sql, connection)
        {
            CommandTimeout = 60
        };

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(new CustomerEntity(
                reader.GetString(0),
                reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
                reader.IsDBNull(6) ? string.Empty : reader.GetString(6)));
        }

        return results;
    }
}
