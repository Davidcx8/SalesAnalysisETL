using System.Diagnostics;
using Microsoft.Extensions.Logging;
using SalesAnalysisETL.Application.DTOs.Transformation;
using SalesAnalysisETL.Application.Interfaces;
using SalesAnalysisETL.Application.Repositories;

namespace SalesAnalysisETL.Application.Services;

public sealed class LoadService : ILoadService
{
    private readonly IDwRepository _dwRepository;
    private readonly ILogger<LoadService> _logger;

    public LoadService(IDwRepository dwRepository, ILogger<LoadService> logger)
    {
        _dwRepository = dwRepository;
        _logger = logger;
    }

    public async Task LoadAsync(TransformedSnapshotDto transformedSnapshot, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();

        _logger.LogInformation("Iniciando carga al Data Warehouse (full refresh). Registros de hechos a procesar: {FactsCount}", transformedSnapshot.SalesFacts.Count);
        await _dwRepository.LoadTransformedDataAsync(transformedSnapshot, cancellationToken);

        stopwatch.Stop();
        _logger.LogInformation("Carga al Data Warehouse finalizada en {ElapsedMs} ms.", stopwatch.ElapsedMilliseconds);
    }
}
