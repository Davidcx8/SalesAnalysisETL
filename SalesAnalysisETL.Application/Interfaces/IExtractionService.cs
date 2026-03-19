using SalesAnalysisETL.Application.DTOs.Extraction;

namespace SalesAnalysisETL.Application.Interfaces;

public interface IExtractionService
{
    Task<ExtractionSnapshotDto> ExtractAsync(CancellationToken cancellationToken);
}
