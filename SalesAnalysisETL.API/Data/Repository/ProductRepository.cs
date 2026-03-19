using Microsoft.Data.SqlClient;
using SalesAnalysisETL.API.Data.Entities;
using SalesAnalysisETL.API.Data.Interface;

namespace SalesAnalysisETL.API.Data.Repository;

public sealed class ProductRepository : IProductRepository
{
    private readonly string _connectionString;

    public ProductRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("SalesAnalysisSystemDB")
            ?? throw new InvalidOperationException("ConnectionStrings:SalesAnalysisSystemDB es obligatorio.");
    }

    public async Task<IReadOnlyCollection<ProductEntity>> GetProductsAsync(CancellationToken cancellationToken)
    {
        const string sql = @"
SELECT
    p.ProductID,
    p.ProductName,
    p.CategoryID,
    c.CategoryName,
    p.Price,
    p.Stock
FROM Products p
INNER JOIN Categories c ON c.CategoryID = p.CategoryID;";

        var results = new List<ProductEntity>();

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(sql, connection)
        {
            CommandTimeout = 60
        };

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(new ProductEntity(
                reader.GetInt32(0),
                reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                reader.GetInt32(2),
                reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                reader.IsDBNull(4) ? 0m : reader.GetDecimal(4),
                reader.IsDBNull(5) ? 0 : reader.GetInt32(5)));
        }

        return results;
    }
}
