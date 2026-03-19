using SalesAnalysisETL.Domain.Entities.API;
using SalesAnalysisETL.Domain.Entities.CSV;
using SalesAnalysisETL.Domain.Entities.DB;

namespace SalesAnalysisETL.Application.DTOs.Extraction;

public sealed class ExtractionSnapshotDto
{
    public DateTime ExecutedAtUtc { get; init; } = DateTime.UtcNow;
    public IReadOnlyCollection<OrderCsvEntity> Orders { get; init; } = [];
    public IReadOnlyCollection<OrderDetailCsvEntity> OrderDetails { get; init; } = [];
    public IReadOnlyCollection<CustomerApiEntity> Customers { get; init; } = [];
    public IReadOnlyCollection<ProductApiEntity> Products { get; init; } = [];
    public IReadOnlyCollection<HistoricalSaleDbEntity> HistoricalSales { get; init; } = [];
}
