using SalesAnalysisETL.Application.DTOs.Extraction;
using SalesAnalysisETL.Application.DTOs.Transformation;

namespace SalesAnalysisETL.Application.Interfaces;

public interface ITransformationService
{
    Task<TransformedSnapshotDto> TransformAsync(ExtractionSnapshotDto extractionSnapshot, CancellationToken cancellationToken);
}
