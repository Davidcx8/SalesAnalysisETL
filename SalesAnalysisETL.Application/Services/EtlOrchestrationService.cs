using Microsoft.Extensions.Logging;
using SalesAnalysisETL.Application.Interfaces;

namespace SalesAnalysisETL.Application.Services;

public sealed class EtlOrchestrationService : IEtlOrchestrationService
{
    private readonly IExtractionService _extractionService;
    private readonly ITransformationService _transformationService;
    private readonly ILoadService _loadService;
    private readonly ILogger<EtlOrchestrationService> _logger;

    public EtlOrchestrationService(
        IExtractionService extractionService,
        ITransformationService transformationService,
        ILoadService loadService,
        ILogger<EtlOrchestrationService> logger)
    {
        _extractionService = extractionService;
        _transformationService = transformationService;
        _loadService = loadService;
        _logger = logger;
    }

    public async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Inicio del flujo ETL completo (Extract, Transform, Load).");

        var extractionSnapshot = await _extractionService.ExtractAsync(cancellationToken);
        var transformedSnapshot = await _transformationService.TransformAsync(extractionSnapshot, cancellationToken);
        await _loadService.LoadAsync(transformedSnapshot, cancellationToken);

        _logger.LogInformation("Flujo ETL completo finalizado correctamente en {UtcNow}.", DateTime.UtcNow);
    }
}
