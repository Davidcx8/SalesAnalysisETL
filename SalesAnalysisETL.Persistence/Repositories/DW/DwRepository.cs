using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SalesAnalysisETL.Application.DTOs.Transformation;
using SalesAnalysisETL.Application.Repositories;
using SalesAnalysisETL.Domain.Entities.DW.Facts;

namespace SalesAnalysisETL.Persistence.Repositories.DW;

public sealed class DwRepository : IDwRepository
{
    private readonly string _dwConnectionString;
    private readonly ILogger<DwRepository> _logger;

    public DwRepository(IConfiguration configuration, ILogger<DwRepository> logger)
    {
        _dwConnectionString = configuration.GetConnectionString("SalesAnalysisSystemDW")
            ?? throw new InvalidOperationException("ConnectionStrings:SalesAnalysisSystemDW es obligatorio.");
        _logger = logger;
    }

    public async Task LoadTransformedDataAsync(TransformedSnapshotDto transformedSnapshot, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_dwConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            await ClearWarehouseAsync(connection, (SqlTransaction)transaction, cancellationToken);

            await BulkInsertDatesAsync(connection, (SqlTransaction)transaction, transformedSnapshot, cancellationToken);
            await BulkInsertCustomersAsync(connection, (SqlTransaction)transaction, transformedSnapshot, cancellationToken);
            await BulkInsertProductsAsync(connection, (SqlTransaction)transaction, transformedSnapshot, cancellationToken);
            await BulkInsertStatusesAsync(connection, (SqlTransaction)transaction, transformedSnapshot, cancellationToken);

            var customerKeys = await GetCustomerKeyMapAsync(connection, (SqlTransaction)transaction, cancellationToken);
            var productKeys = await GetProductKeyMapAsync(connection, (SqlTransaction)transaction, cancellationToken);
            var statusKeys = await GetStatusKeyMapAsync(connection, (SqlTransaction)transaction, cancellationToken);

            await BulkInsertFactsAsync(connection, (SqlTransaction)transaction, transformedSnapshot.SalesFacts, customerKeys, productKeys, statusKeys, cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "Carga FULL REFRESH completada en DW. Dates: {Dates}, Customers: {Customers}, Products: {Products}, Statuses: {Statuses}, Facts: {Facts}",
                transformedSnapshot.Dates.Count,
                transformedSnapshot.Customers.Count,
                transformedSnapshot.Products.Count,
                transformedSnapshot.Statuses.Count,
                transformedSnapshot.SalesFacts.Count);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private static async Task ClearWarehouseAsync(SqlConnection connection, SqlTransaction transaction, CancellationToken cancellationToken)
    {
        const string sql = @"
DELETE FROM FACT_Sales;
DELETE FROM DIM_OrderStatus;
DELETE FROM DIM_Product;
DELETE FROM DIM_Customer;
DELETE FROM DIM_Date;

DBCC CHECKIDENT ('DIM_Customer', RESEED, 0);
DBCC CHECKIDENT ('DIM_Product', RESEED, 0);
DBCC CHECKIDENT ('DIM_OrderStatus', RESEED, 0);";

        await using var command = new SqlCommand(sql, connection, transaction)
        {
            CommandTimeout = 180
        };

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task BulkInsertDatesAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        TransformedSnapshotDto snapshot,
        CancellationToken cancellationToken)
    {
        if (snapshot.Dates.Count == 0)
        {
            return;
        }

        var table = new DataTable();
        table.Columns.Add("DateKey", typeof(int));
        table.Columns.Add("FullDate", typeof(DateTime));
        table.Columns.Add("Year", typeof(int));
        table.Columns.Add("Quarter", typeof(int));
        table.Columns.Add("QuarterName", typeof(string));
        table.Columns.Add("Month", typeof(int));
        table.Columns.Add("MonthName", typeof(string));
        table.Columns.Add("Week", typeof(int));
        table.Columns.Add("Day", typeof(int));
        table.Columns.Add("DayOfWeekNum", typeof(int));
        table.Columns.Add("DayOfWeekName", typeof(string));
        table.Columns.Add("IsWeekend", typeof(bool));

        foreach (var d in snapshot.Dates.GroupBy(x => x.DateKey).Select(g => g.First()))
        {
            table.Rows.Add(
                d.DateKey,
                d.FullDate,
                d.Year,
                d.Quarter,
                Truncate(d.QuarterName, 10),
                d.Month,
                Truncate(d.MonthName, 20),
                d.Week,
                d.Day,
                d.DayOfWeekNum,
                Truncate(d.DayOfWeekName, 15),
                d.IsWeekend);
        }

        using var bulk = CreateBulkCopy(connection, transaction, "DIM_Date");
        AddMappings(bulk,
            "DateKey", "FullDate", "Year", "Quarter", "QuarterName", "Month", "MonthName", "Week", "Day", "DayOfWeekNum", "DayOfWeekName", "IsWeekend");

        await bulk.WriteToServerAsync(table, cancellationToken);
    }

    private async Task BulkInsertCustomersAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        TransformedSnapshotDto snapshot,
        CancellationToken cancellationToken)
    {
        if (snapshot.Customers.Count == 0)
        {
            return;
        }

        var table = new DataTable();
        table.Columns.Add("CustomerID", typeof(string));
        table.Columns.Add("FirstName", typeof(string));
        table.Columns.Add("LastName", typeof(string));
        table.Columns.Add("FullName", typeof(string));
        table.Columns.Add("Email", typeof(string));
        table.Columns.Add("Phone", typeof(string));
        table.Columns.Add("City", typeof(string));
        table.Columns.Add("Country", typeof(string));

        var truncatedCount = 0;

        foreach (var c in snapshot.Customers.GroupBy(x => x.CustomerID, StringComparer.OrdinalIgnoreCase).Select(g => g.First()))
        {
            var customerId = Truncate(c.CustomerID, 20, ref truncatedCount);
            var firstName = Truncate(c.FirstName, 50, ref truncatedCount);
            var lastName = Truncate(c.LastName, 50, ref truncatedCount);
            var fullName = Truncate(c.FullName, 105, ref truncatedCount);
            var email = Truncate(c.Email, 100, ref truncatedCount);
            var phone = Truncate(c.Phone, 30, ref truncatedCount);
            var city = Truncate(c.City, 50, ref truncatedCount);
            var country = Truncate(c.Country, 150, ref truncatedCount);

            table.Rows.Add(customerId, firstName, lastName, fullName, email, phone, city, country);
        }

        if (truncatedCount > 0)
        {
            _logger.LogWarning("Se truncaron {TruncatedCount} valores de texto al cargar DIM_Customer para cumplir longitudes del esquema DW.", truncatedCount);
        }

        using var bulk = CreateBulkCopy(connection, transaction, "DIM_Customer");
        AddMappings(bulk,
            "CustomerID", "FirstName", "LastName", "FullName", "Email", "Phone", "City", "Country");

        await bulk.WriteToServerAsync(table, cancellationToken);
    }

    private async Task BulkInsertProductsAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        TransformedSnapshotDto snapshot,
        CancellationToken cancellationToken)
    {
        if (snapshot.Products.Count == 0)
        {
            return;
        }

        var table = new DataTable();
        table.Columns.Add("ProductID", typeof(int));
        table.Columns.Add("ProductName", typeof(string));
        table.Columns.Add("CategoryID", typeof(int));
        table.Columns.Add("CategoryName", typeof(string));
        table.Columns.Add("Price", typeof(decimal));

        var truncatedCount = 0;

        foreach (var p in snapshot.Products.GroupBy(x => x.ProductID).Select(g => g.First()))
        {
            table.Rows.Add(
                p.ProductID,
                Truncate(p.ProductName, 100, ref truncatedCount),
                p.CategoryID,
                Truncate(p.CategoryName, 50, ref truncatedCount),
                p.Price);
        }

        if (truncatedCount > 0)
        {
            _logger.LogWarning("Se truncaron {TruncatedCount} valores de texto al cargar DIM_Product para cumplir longitudes del esquema DW.", truncatedCount);
        }

        using var bulk = CreateBulkCopy(connection, transaction, "DIM_Product");
        AddMappings(bulk,
            "ProductID", "ProductName", "CategoryID", "CategoryName", "Price");

        await bulk.WriteToServerAsync(table, cancellationToken);
    }

    private async Task BulkInsertStatusesAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        TransformedSnapshotDto snapshot,
        CancellationToken cancellationToken)
    {
        if (snapshot.Statuses.Count == 0)
        {
            return;
        }

        var table = new DataTable();
        table.Columns.Add("StatusName", typeof(string));

        var truncatedCount = 0;

        foreach (var s in snapshot.Statuses.GroupBy(x => x.StatusName, StringComparer.OrdinalIgnoreCase).Select(g => g.First()))
        {
            table.Rows.Add(Truncate(s.StatusName, 30, ref truncatedCount));
        }

        if (truncatedCount > 0)
        {
            _logger.LogWarning("Se truncaron {TruncatedCount} valores de texto al cargar DIM_OrderStatus para cumplir longitudes del esquema DW.", truncatedCount);
        }

        using var bulk = CreateBulkCopy(connection, transaction, "DIM_OrderStatus");
        AddMappings(bulk,
            "StatusName");

        await bulk.WriteToServerAsync(table, cancellationToken);
    }

    private static async Task<Dictionary<string, int>> GetCustomerKeyMapAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        const string sql = "SELECT CustomerID, CustomerKey FROM DIM_Customer;";

        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        await using var command = new SqlCommand(sql, connection, transaction)
        {
            CommandTimeout = 120
        };

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            map[reader.GetString(0)] = reader.GetInt32(1);
        }

        return map;
    }

    private static async Task<Dictionary<int, int>> GetProductKeyMapAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        const string sql = "SELECT ProductID, ProductKey FROM DIM_Product;";

        var map = new Dictionary<int, int>();

        await using var command = new SqlCommand(sql, connection, transaction)
        {
            CommandTimeout = 120
        };

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            map[reader.GetInt32(0)] = reader.GetInt32(1);
        }

        return map;
    }

    private static async Task<Dictionary<string, int>> GetStatusKeyMapAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        const string sql = "SELECT StatusName, StatusKey FROM DIM_OrderStatus;";

        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        await using var command = new SqlCommand(sql, connection, transaction)
        {
            CommandTimeout = 120
        };

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            map[reader.GetString(0)] = reader.GetInt32(1);
        }

        return map;
    }

    private async Task BulkInsertFactsAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        IReadOnlyCollection<SalesFactEntity> facts,
        IReadOnlyDictionary<string, int> customerKeys,
        IReadOnlyDictionary<int, int> productKeys,
        IReadOnlyDictionary<string, int> statusKeys,
        CancellationToken cancellationToken)
    {
        if (facts.Count == 0)
        {
            return;
        }

        var table = new DataTable();
        table.Columns.Add("DateKey", typeof(int));
        table.Columns.Add("CustomerKey", typeof(int));
        table.Columns.Add("ProductKey", typeof(int));
        table.Columns.Add("StatusKey", typeof(int));
        table.Columns.Add("OrderID", typeof(int));
        table.Columns.Add("Quantity", typeof(int));
        table.Columns.Add("UnitPrice", typeof(decimal));
        table.Columns.Add("TotalPrice", typeof(decimal));
        table.Columns.Add("Discount", typeof(decimal));

        var skipped = 0;

        foreach (var fact in facts.GroupBy(f => (f.OrderID, f.ProductID)).Select(g => g.First()))
        {
            if (!customerKeys.TryGetValue(fact.CustomerID, out var customerKey) ||
                !productKeys.TryGetValue(fact.ProductID, out var productKey) ||
                !statusKeys.TryGetValue(fact.StatusName, out var statusKey))
            {
                skipped++;
                continue;
            }

            table.Rows.Add(
                fact.DateKey,
                customerKey,
                productKey,
                statusKey,
                fact.OrderID,
                fact.Quantity,
                fact.UnitPrice,
                fact.TotalPrice,
                fact.Discount);
        }

        if (table.Rows.Count == 0)
        {
            _logger.LogWarning("No se insertaron hechos. Registros omitidos por claves faltantes: {SkippedFacts}", skipped);
            return;
        }

        using var bulk = CreateBulkCopy(connection, transaction, "FACT_Sales");
        AddMappings(bulk,
            "DateKey", "CustomerKey", "ProductKey", "StatusKey", "OrderID", "Quantity", "UnitPrice", "TotalPrice", "Discount");

        await bulk.WriteToServerAsync(table, cancellationToken);

        _logger.LogInformation("Filas insertadas en FACT_Sales: {InsertedRows}. Filas omitidas: {SkippedRows}", table.Rows.Count, skipped);
    }

    private static SqlBulkCopy CreateBulkCopy(SqlConnection connection, SqlTransaction transaction, string destinationTable)
        => new(connection, SqlBulkCopyOptions.CheckConstraints, transaction)
        {
            DestinationTableName = destinationTable,
            BulkCopyTimeout = 180
        };

    private static void AddMappings(SqlBulkCopy bulk, params string[] columns)
    {
        foreach (var column in columns)
        {
            bulk.ColumnMappings.Add(column, column);
        }
    }

    private static string Truncate(string? value, int maxLength)
        => string.IsNullOrEmpty(value)
            ? string.Empty
            : (value.Length <= maxLength ? value : value[..maxLength]);

    private static string Truncate(string? value, int maxLength, ref int truncatedCount)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        if (value.Length <= maxLength)
        {
            return value;
        }

        truncatedCount++;
        return value[..maxLength];
    }
}
