namespace SalesAnalysisETL.Application.Interfaces;

public interface IEtlOrchestrationService
{
    Task RunOnceAsync(CancellationToken cancellationToken);
}
