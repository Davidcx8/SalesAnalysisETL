using SalesAnalysisETL.Application.DTOs.Transformation;

namespace SalesAnalysisETL.Application.Interfaces;

public interface ILoadService
{
    Task LoadAsync(TransformedSnapshotDto transformedSnapshot, CancellationToken cancellationToken);
}
