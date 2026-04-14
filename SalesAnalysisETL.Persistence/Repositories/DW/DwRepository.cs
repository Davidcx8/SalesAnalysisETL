using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SalesAnalysisETL.Application.DTOs.Transformation;
using SalesAnalysisETL.Application.Repositories;
using SalesAnalysisETL.Domain.Entities.DW.Dimensions;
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
            await UpsertDatesAsync(connection, (SqlTransaction)transaction, transformedSnapshot.Dates, cancellationToken);
            await UpsertCustomersAsync(connection, (SqlTransaction)transaction, transformedSnapshot.Customers, cancellationToken);
            await UpsertProductsAsync(connection, (SqlTransaction)transaction, transformedSnapshot.Products, cancellationToken);
            await UpsertStatusesAsync(connection, (SqlTransaction)transaction, transformedSnapshot.Statuses, cancellationToken);

            var customerKeys = await GetCustomerKeyMapAsync(connection, (SqlTransaction)transaction, transformedSnapshot.Customers.Select(c => c.CustomerID), cancellationToken);
            var productKeys = await GetProductKeyMapAsync(connection, (SqlTransaction)transaction, transformedSnapshot.Products.Select(p => p.ProductID), cancellationToken);
            var statusKeys = await GetStatusKeyMapAsync(connection, (SqlTransaction)transaction, transformedSnapshot.Statuses.Select(s => s.StatusName), cancellationToken);

            await InsertFactsAsync(connection, (SqlTransaction)transaction, transformedSnapshot.SalesFacts, customerKeys, productKeys, statusKeys, cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private static async Task UpsertDatesAsync(SqlConnection connection, SqlTransaction transaction, IReadOnlyCollection<DateDimensionEntity> dates, CancellationToken cancellationToken)
    {
        if (dates.Count == 0)
        {
            return;
        }

        foreach (var date in dates)
        {
            var sql = @"
IF EXISTS (SELECT 1 FROM DIM_Date WHERE DateKey = @DateKey)
BEGIN
    UPDATE DIM_Date
    SET FullDate = @FullDate,
        [Year] = @Year,
        Quarter = @Quarter,
        QuarterName = @QuarterName,
        [Month] = @Month,
        MonthName = @MonthName,
        [Week] = @Week,
        [Day] = @Day,
        DayOfWeekNum = @DayOfWeekNum,
        DayOfWeekName = @DayOfWeekName,
        IsWeekend = @IsWeekend
    WHERE DateKey = @DateKey;
END
ELSE
BEGIN
    INSERT INTO DIM_Date (
        DateKey, FullDate, [Year], Quarter, QuarterName, [Month], MonthName, [Week], [Day], DayOfWeekNum, DayOfWeekName, IsWeekend)
    VALUES (
        @DateKey, @FullDate, @Year, @Quarter, @QuarterName, @Month, @MonthName, @Week, @Day, @DayOfWeekNum, @DayOfWeekName, @IsWeekend);
END";

            await using var command = new SqlCommand(sql, connection, transaction);
            command.Parameters.AddWithValue("@DateKey", date.DateKey);
            command.Parameters.AddWithValue("@FullDate", date.FullDate.Date);
            command.Parameters.AddWithValue("@Year", date.Year);
            command.Parameters.AddWithValue("@Quarter", date.Quarter);
            command.Parameters.AddWithValue("@QuarterName", date.QuarterName);
            command.Parameters.AddWithValue("@Month", date.Month);
            command.Parameters.AddWithValue("@MonthName", date.MonthName);
            command.Parameters.AddWithValue("@Week", date.Week);
            command.Parameters.AddWithValue("@Day", date.Day);
            command.Parameters.AddWithValue("@DayOfWeekNum", date.DayOfWeekNum);
            command.Parameters.AddWithValue("@DayOfWeekName", date.DayOfWeekName);
            command.Parameters.AddWithValue("@IsWeekend", date.IsWeekend);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private static async Task UpsertCustomersAsync(SqlConnection connection, SqlTransaction transaction, IReadOnlyCollection<CustomerDimensionEntity> customers, CancellationToken cancellationToken)
    {
        if (customers.Count == 0)
        {
            return;
        }

        const string sql = @"
IF EXISTS (SELECT 1 FROM DIM_Customer WHERE CustomerID = @CustomerID)
BEGIN
    UPDATE DIM_Customer
    SET FirstName = @FirstName,
        LastName = @LastName,
        FullName = @FullName,
        Email = @Email,
        Phone = @Phone,
        City = @City,
        Country = @Country,
        LoadDate = GETDATE()
    WHERE CustomerID = @CustomerID;
END
ELSE
BEGIN
    INSERT INTO DIM_Customer (CustomerID, FirstName, LastName, FullName, Email, Phone, City, Country)
    VALUES (@CustomerID, @FirstName, @LastName, @FullName, @Email, @Phone, @City, @Country);
END";

        foreach (var customer in customers)
        {
            await using var command = new SqlCommand(sql, connection, transaction);
            command.Parameters.AddWithValue("@CustomerID", customer.CustomerID);
            command.Parameters.AddWithValue("@FirstName", customer.FirstName);
            command.Parameters.AddWithValue("@LastName", customer.LastName);
            command.Parameters.AddWithValue("@FullName", customer.FullName);
            command.Parameters.AddWithValue("@Email", customer.Email);
            command.Parameters.AddWithValue("@Phone", customer.Phone);
            command.Parameters.AddWithValue("@City", customer.City);
            command.Parameters.AddWithValue("@Country", customer.Country);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private static async Task UpsertProductsAsync(SqlConnection connection, SqlTransaction transaction, IReadOnlyCollection<ProductDimensionEntity> products, CancellationToken cancellationToken)
    {
        if (products.Count == 0)
        {
            return;
        }

        const string sql = @"
IF EXISTS (SELECT 1 FROM DIM_Product WHERE ProductID = @ProductID)
BEGIN
    UPDATE DIM_Product
    SET ProductName = @ProductName,
        CategoryID = @CategoryID,
        CategoryName = @CategoryName,
        Price = @Price,
        LoadDate = GETDATE()
    WHERE ProductID = @ProductID;
END
ELSE
BEGIN
    INSERT INTO DIM_Product (ProductID, ProductName, CategoryID, CategoryName, Price)
    VALUES (@ProductID, @ProductName, @CategoryID, @CategoryName, @Price);
END";

        foreach (var product in products)
        {
            await using var command = new SqlCommand(sql, connection, transaction);
            command.Parameters.AddWithValue("@ProductID", product.ProductID);
            command.Parameters.AddWithValue("@ProductName", product.ProductName);
            command.Parameters.AddWithValue("@CategoryID", product.CategoryID);
            command.Parameters.AddWithValue("@CategoryName", product.CategoryName);
            command.Parameters.AddWithValue("@Price", product.Price);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private static async Task UpsertStatusesAsync(SqlConnection connection, SqlTransaction transaction, IReadOnlyCollection<OrderStatusDimensionEntity> statuses, CancellationToken cancellationToken)
    {
        if (statuses.Count == 0)
        {
            return;
        }

        const string sql = @"
IF NOT EXISTS (SELECT 1 FROM DIM_OrderStatus WHERE StatusName = @StatusName)
BEGIN
    INSERT INTO DIM_OrderStatus (StatusName)
    VALUES (@StatusName);
END";

        foreach (var status in statuses)
        {
            await using var command = new SqlCommand(sql, connection, transaction);
            command.Parameters.AddWithValue("@StatusName", status.StatusName);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private static async Task<Dictionary<string, int>> GetCustomerKeyMapAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        IEnumerable<string> customerIds,
        CancellationToken cancellationToken)
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var id in customerIds.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            const string sql = "SELECT TOP 1 CustomerKey FROM DIM_Customer WHERE CustomerID = @CustomerID ORDER BY CustomerKey DESC;";
            await using var command = new SqlCommand(sql, connection, transaction);
            command.Parameters.AddWithValue("@CustomerID", id);

            var result = await command.ExecuteScalarAsync(cancellationToken);
            if (result is not null and not DBNull)
            {
                map[id] = Convert.ToInt32(result);
            }
        }

        return map;
    }

    private static async Task<Dictionary<int, int>> GetProductKeyMapAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        IEnumerable<int> productIds,
        CancellationToken cancellationToken)
    {
        var map = new Dictionary<int, int>();
        foreach (var id in productIds.Distinct())
        {
            const string sql = "SELECT TOP 1 ProductKey FROM DIM_Product WHERE ProductID = @ProductID ORDER BY ProductKey DESC;";
            await using var command = new SqlCommand(sql, connection, transaction);
            command.Parameters.AddWithValue("@ProductID", id);

            var result = await command.ExecuteScalarAsync(cancellationToken);
            if (result is not null and not DBNull)
            {
                map[id] = Convert.ToInt32(result);
            }
        }

        return map;
    }

    private static async Task<Dictionary<string, int>> GetStatusKeyMapAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        IEnumerable<string> statuses,
        CancellationToken cancellationToken)
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var status in statuses.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            const string sql = "SELECT TOP 1 StatusKey FROM DIM_OrderStatus WHERE StatusName = @StatusName;";
            await using var command = new SqlCommand(sql, connection, transaction);
            command.Parameters.AddWithValue("@StatusName", status);

            var result = await command.ExecuteScalarAsync(cancellationToken);
            if (result is not null and not DBNull)
            {
                map[status] = Convert.ToInt32(result);
            }
        }

        return map;
    }

    private async Task InsertFactsAsync(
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

        var stagedFacts = new DataTable();
        stagedFacts.Columns.Add("DateKey", typeof(int));
        stagedFacts.Columns.Add("CustomerKey", typeof(int));
        stagedFacts.Columns.Add("ProductKey", typeof(int));
        stagedFacts.Columns.Add("StatusKey", typeof(int));
        stagedFacts.Columns.Add("OrderID", typeof(int));
        stagedFacts.Columns.Add("Quantity", typeof(int));
        stagedFacts.Columns.Add("UnitPrice", typeof(decimal));
        stagedFacts.Columns.Add("TotalPrice", typeof(decimal));
        stagedFacts.Columns.Add("Discount", typeof(decimal));

        var distinctFacts = facts
            .GroupBy(f => (f.OrderID, f.ProductID))
            .Select(g => g.First());

        var skippedFacts = 0;

        foreach (var fact in distinctFacts)
        {
            if (!customerKeys.TryGetValue(fact.CustomerID, out var customerKey) ||
                !productKeys.TryGetValue(fact.ProductID, out var productKey) ||
                !statusKeys.TryGetValue(fact.StatusName, out var statusKey))
            {
                skippedFacts++;
                continue;
            }

            stagedFacts.Rows.Add(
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

        if (stagedFacts.Rows.Count == 0)
        {
            _logger.LogWarning("No se pudieron insertar hechos. Registros omitidos por claves faltantes: {SkippedFacts}", skippedFacts);
            return;
        }

        const string createStageSql = @"
CREATE TABLE #FactSalesStage (
    DateKey INT NOT NULL,
    CustomerKey INT NOT NULL,
    ProductKey INT NOT NULL,
    StatusKey INT NOT NULL,
    OrderID INT NOT NULL,
    Quantity INT NULL,
    UnitPrice DECIMAL(10,2) NULL,
    TotalPrice DECIMAL(10,2) NULL,
    Discount DECIMAL(10,2) NULL
);";

        await using (var createStage = new SqlCommand(createStageSql, connection, transaction))
        {
            await createStage.ExecuteNonQueryAsync(cancellationToken);
        }

        using (var bulk = new SqlBulkCopy(connection, SqlBulkCopyOptions.Default, transaction))
        {
            bulk.DestinationTableName = "#FactSalesStage";
            await bulk.WriteToServerAsync(stagedFacts, cancellationToken);
        }

        const string insertFactSql = @"
INSERT INTO FACT_Sales (
    DateKey,
    CustomerKey,
    ProductKey,
    StatusKey,
    OrderID,
    Quantity,
    UnitPrice,
    TotalPrice,
    Discount)
SELECT
    s.DateKey,
    s.CustomerKey,
    s.ProductKey,
    s.StatusKey,
    s.OrderID,
    s.Quantity,
    s.UnitPrice,
    s.TotalPrice,
    s.Discount
FROM #FactSalesStage s
WHERE NOT EXISTS (
    SELECT 1
    FROM FACT_Sales f
    WHERE f.OrderID = s.OrderID
      AND f.ProductKey = s.ProductKey
);";

        await using (var insertFact = new SqlCommand(insertFactSql, connection, transaction))
        {
            var inserted = await insertFact.ExecuteNonQueryAsync(cancellationToken);
            _logger.LogInformation("Filas insertadas en FACT_Sales: {InsertedRows}. Filas omitidas: {SkippedRows}", inserted, skippedFacts);
        }
    }
}
