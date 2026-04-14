using SalesAnalysisETL.Application.DTOs.Transformation;

namespace SalesAnalysisETL.Application.Repositories;

public interface IDwRepository
{
    Task LoadTransformedDataAsync(TransformedSnapshotDto transformedSnapshot, CancellationToken cancellationToken);
}
