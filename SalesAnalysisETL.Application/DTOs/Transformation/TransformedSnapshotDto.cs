using SalesAnalysisETL.Domain.Entities.DW.Dimensions;
using SalesAnalysisETL.Domain.Entities.DW.Facts;

namespace SalesAnalysisETL.Application.DTOs.Transformation;

public sealed class TransformedSnapshotDto
{
    public DateTime ExecutedAtUtc { get; init; } = DateTime.UtcNow;
    public IReadOnlyCollection<DateDimensionEntity> Dates { get; init; } = [];
    public IReadOnlyCollection<CustomerDimensionEntity> Customers { get; init; } = [];
    public IReadOnlyCollection<ProductDimensionEntity> Products { get; init; } = [];
    public IReadOnlyCollection<OrderStatusDimensionEntity> Statuses { get; init; } = [];
    public IReadOnlyCollection<SalesFactEntity> SalesFacts { get; init; } = [];
}
