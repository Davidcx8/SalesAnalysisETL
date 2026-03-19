using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SalesAnalysisETL.Application.Repositories;
using SalesAnalysisETL.Domain.Entities.DB;

namespace SalesAnalysisETL.Persistence.Repositories.DB;

public sealed class DbSourceRepository : IDbSourceRepository
{
    private readonly string _connectionString;
    private readonly ILogger<DbSourceRepository> _logger;

    public DbSourceRepository(IConfiguration configuration, ILogger<DbSourceRepository> logger)
    {
        _connectionString = configuration.GetConnectionString("SalesAnalysisSystemDB")
            ?? throw new InvalidOperationException("ConnectionStrings:SalesAnalysisSystemDB es obligatorio.");
        _logger = logger;
    }

    public async Task<IReadOnlyCollection<HistoricalSaleDbEntity>> GetHistoricalSalesAsync(CancellationToken cancellationToken)
    {
        const string sql = @"
SELECT
    o.OrderID,
    o.CustomerID,
    o.OrderDate,
    o.Status,
    od.ProductID,
    od.Quantity,
    CAST(p.Price AS DECIMAL(10,2)) AS UnitPrice,
    CAST(od.Quantity * p.Price AS DECIMAL(10,2)) AS TotalPrice
FROM Orders o
INNER JOIN OrderDetails od ON od.OrderID = o.OrderID
INNER JOIN Products p ON p.ProductID = od.ProductID;";

        var results = new List<HistoricalSaleDbEntity>();

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(sql, connection)
        {
            CommandTimeout = 120
        };

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(new HistoricalSaleDbEntity(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetDateTime(2),
                reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                reader.GetInt32(4),
                reader.IsDBNull(5) ? 0 : reader.GetInt32(5),
                reader.IsDBNull(6) ? 0m : reader.GetDecimal(6),
                reader.IsDBNull(7) ? 0m : reader.GetDecimal(7)));
        }

        _logger.LogInformation("Se extrajeron {Count} registros de ventas históricas de SalesAnalysisSystemDB.", results.Count);
        return results;
    }
}
