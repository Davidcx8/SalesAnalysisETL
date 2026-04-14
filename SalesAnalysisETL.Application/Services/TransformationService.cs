using System.Globalization;
using Microsoft.Extensions.Logging;
using SalesAnalysisETL.Application.DTOs.Extraction;
using SalesAnalysisETL.Application.DTOs.Transformation;
using SalesAnalysisETL.Application.Interfaces;
using SalesAnalysisETL.Domain.Entities.CSV;
using SalesAnalysisETL.Domain.Entities.DW.Dimensions;
using SalesAnalysisETL.Domain.Entities.DW.Facts;

namespace SalesAnalysisETL.Application.Services;

public sealed class TransformationService : ITransformationService
{
    private readonly ILogger<TransformationService> _logger;

    public TransformationService(ILogger<TransformationService> logger)
    {
        _logger = logger;
    }

    public Task<TransformedSnapshotDto> TransformAsync(ExtractionSnapshotDto extractionSnapshot, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var normalizedCustomers = extractionSnapshot.Customers
            .Where(c => !string.IsNullOrWhiteSpace(c.CustomerID))
            .GroupBy(c => NormalizeCode(c.CustomerID))
            .Select(g =>
            {
                var customer = g.First();
                var firstName = NormalizeText(customer.FirstName);
                var lastName = NormalizeText(customer.LastName);
                var fullName = $"{firstName} {lastName}".Trim();

                return new CustomerDimensionEntity(
                    NormalizeCode(customer.CustomerID),
                    firstName,
                    lastName,
                    fullName,
                    NormalizeText(customer.Email),
                    NormalizeText(customer.Phone),
                    NormalizeText(customer.City),
                    NormalizeText(customer.Country));
            })
            .ToList();

        var normalizedProducts = extractionSnapshot.Products
            .GroupBy(p => p.ProductID)
            .Select(g =>
            {
                var product = g.First();
                return new ProductDimensionEntity(
                    product.ProductID,
                    NormalizeText(product.ProductName),
                    product.CategoryID,
                    NormalizeText(product.CategoryName),
                    product.Price < 0 ? 0m : product.Price);
            })
            .ToList();

        var orderLookup = extractionSnapshot.Orders
            .GroupBy(o => o.OrderID)
            .ToDictionary(g => g.Key, g => NormalizeOrder(g.First()));

        var csvFacts = new List<SalesFactEntity>();
        foreach (var detail in extractionSnapshot.OrderDetails.GroupBy(d => (d.OrderID, d.ProductID)).Select(g => g.First()))
        {
            if (!orderLookup.TryGetValue(detail.OrderID, out var order))
            {
                continue;
            }

            var quantity = Math.Max(0, detail.Quantity);
            var unitPrice = quantity == 0 ? 0m : SafeRound(detail.TotalPrice / quantity);
            var totalPrice = SafeRound(quantity * unitPrice);

            csvFacts.Add(new SalesFactEntity(
                BuildDateKey(order.OrderDate),
                NormalizeCode(order.CustomerID),
                detail.ProductID,
                NormalizeStatus(order.Status),
                detail.OrderID,
                quantity,
                unitPrice,
                totalPrice));
        }

        var historicalFacts = extractionSnapshot.HistoricalSales
            .GroupBy(h => (h.OrderID, h.ProductID))
            .Select(g =>
            {
                var item = g.First();
                var quantity = Math.Max(0, item.Quantity);
                var unitPrice = item.UnitPrice < 0 ? 0m : item.UnitPrice;
                var totalPrice = SafeRound(quantity * unitPrice);

                return new SalesFactEntity(
                    BuildDateKey(item.OrderDate),
                    NormalizeCode(item.CustomerID),
                    item.ProductID,
                    NormalizeStatus(item.Status),
                    item.OrderID,
                    quantity,
                    SafeRound(unitPrice),
                    totalPrice);
            })
            .ToList();

        var factByNaturalKey = new Dictionary<(int OrderID, int ProductID), SalesFactEntity>();

        foreach (var fact in historicalFacts)
        {
            factByNaturalKey[(fact.OrderID, fact.ProductID)] = fact;
        }

        foreach (var fact in csvFacts)
        {
            factByNaturalKey.TryAdd((fact.OrderID, fact.ProductID), fact);
        }

        var normalizedFacts = factByNaturalKey.Values
            .Where(f => !string.IsNullOrWhiteSpace(f.CustomerID))
            .Where(f => f.ProductID > 0)
            .ToList();

        var existingCustomerIds = normalizedCustomers.Select(c => c.CustomerID).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missingCustomers = normalizedFacts
            .Select(f => f.CustomerID)
            .Where(id => !existingCustomerIds.Contains(id))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(id => new CustomerDimensionEntity(id, string.Empty, string.Empty, id, string.Empty, string.Empty, string.Empty, string.Empty));

        normalizedCustomers.AddRange(missingCustomers);

        var existingProductIds = normalizedProducts.Select(p => p.ProductID).ToHashSet();
        var missingProducts = normalizedFacts
            .Select(f => f.ProductID)
            .Where(id => !existingProductIds.Contains(id))
            .Distinct()
            .Select(id => new ProductDimensionEntity(id, $"UNKNOWN-{id}", 0, "Unknown", 0m));

        normalizedProducts.AddRange(missingProducts);

        var dateDimensions = normalizedFacts
            .Select(f => ParseDateFromDateKey(f.DateKey))
            .Distinct()
            .Select(CreateDateDimension)
            .OrderBy(d => d.DateKey)
            .ToList();

        var statusDimensions = normalizedFacts
            .Select(f => f.StatusName)
            .Where(status => !string.IsNullOrWhiteSpace(status))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(status => new OrderStatusDimensionEntity(status))
            .ToList();

        var transformedSnapshot = new TransformedSnapshotDto
        {
            ExecutedAtUtc = DateTime.UtcNow,
            Dates = dateDimensions,
            Customers = normalizedCustomers
                .GroupBy(c => c.CustomerID, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .ToList(),
            Products = normalizedProducts
                .GroupBy(p => p.ProductID)
                .Select(g => g.First())
                .ToList(),
            Statuses = statusDimensions,
            SalesFacts = normalizedFacts
        };

        _logger.LogInformation(
            "Transformación completada. Dates: {Dates}, Customers: {Customers}, Products: {Products}, Statuses: {Statuses}, Facts: {Facts}",
            transformedSnapshot.Dates.Count,
            transformedSnapshot.Customers.Count,
            transformedSnapshot.Products.Count,
            transformedSnapshot.Statuses.Count,
            transformedSnapshot.SalesFacts.Count);

        return Task.FromResult(transformedSnapshot);
    }

    private static OrderCsvEntity NormalizeOrder(OrderCsvEntity order)
        => order with
        {
            CustomerID = NormalizeCode(order.CustomerID),
            Status = NormalizeStatus(order.Status),
            OrderDate = order.OrderDate.Date
        };

    private static DateDimensionEntity CreateDateDimension(DateTime date)
    {
        var calendar = CultureInfo.InvariantCulture.Calendar;
        var quarter = (date.Month - 1) / 3 + 1;

        return new DateDimensionEntity(
            BuildDateKey(date),
            date.Date,
            date.Year,
            quarter,
            $"Q{quarter}",
            date.Month,
            date.ToString("MMMM", CultureInfo.InvariantCulture),
            calendar.GetWeekOfYear(date, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday),
            date.Day,
            (int)date.DayOfWeek,
            date.ToString("dddd", CultureInfo.InvariantCulture),
            date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday);
    }

    private static string NormalizeStatus(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "Unknown";
        }

        var normalized = NormalizeText(value).ToLowerInvariant();
        return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(normalized);
    }

    private static string NormalizeCode(string? value)
        => NormalizeText(value).ToUpperInvariant();

    private static string NormalizeText(string? value)
        => string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();

    private static int BuildDateKey(DateTime value)
        => value.Year * 10000 + value.Month * 100 + value.Day;

    private static DateTime ParseDateFromDateKey(int dateKey)
    {
        var year = dateKey / 10000;
        var month = (dateKey / 100) % 100;
        var day = dateKey % 100;
        return new DateTime(year, month, day);
    }

    private static decimal SafeRound(decimal value)
        => decimal.Round(value, 2, MidpointRounding.AwayFromZero);
}
