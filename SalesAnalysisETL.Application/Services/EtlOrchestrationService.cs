using System.Diagnostics;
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

        var total = Stopwatch.StartNew();

        var extractionWatch = Stopwatch.StartNew();
        var extractionSnapshot = await _extractionService.ExtractAsync(cancellationToken);
        extractionWatch.Stop();

        var transformationWatch = Stopwatch.StartNew();
        var transformedSnapshot = await _transformationService.TransformAsync(extractionSnapshot, cancellationToken);
        transformationWatch.Stop();

        var loadWatch = Stopwatch.StartNew();
        await _loadService.LoadAsync(transformedSnapshot, cancellationToken);
        loadWatch.Stop();

        total.Stop();

        _logger.LogInformation(
            "Flujo ETL finalizado correctamente. Extract: {ExtractMs} ms, Transform: {TransformMs} ms, Load: {LoadMs} ms, Total: {TotalMs} ms",
            extractionWatch.ElapsedMilliseconds,
            transformationWatch.ElapsedMilliseconds,
            loadWatch.ElapsedMilliseconds,
            total.ElapsedMilliseconds);
    }
}
