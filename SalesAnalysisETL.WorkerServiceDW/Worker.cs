using Microsoft.Extensions.Options;
using SalesAnalysisETL.Application.Interfaces;

namespace SalesAnalysisETL.WorkerServiceDW
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly WorkerOptions _workerOptions;

        public Worker(
            ILogger<Worker> logger,
            IServiceScopeFactory scopeFactory,
            IOptions<WorkerOptions> workerOptions)
        {
            _logger = logger;
            _scopeFactory = scopeFactory;
            _workerOptions = workerOptions.Value;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Worker ETL iniciado. Intervalo: {Seconds} segundos.", _workerOptions.RunIntervalSeconds);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var extractionService = scope.ServiceProvider.GetRequiredService<IExtractionService>();

                    var extractionResult = await extractionService.ExtractAsync(stoppingToken);

                    _logger.LogInformation(
                        "Extracción completada en {ExecutedAtUtc}. Orders: {Orders}, OrderDetails: {OrderDetails}, Customers: {Customers}, Products: {Products}, HistoricalSales: {HistoricalSales}",
                        extractionResult.ExecutedAtUtc,
                        extractionResult.Orders.Count,
                        extractionResult.OrderDetails.Count,
                        extractionResult.Customers.Count,
                        extractionResult.Products.Count,
                        extractionResult.HistoricalSales.Count);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    _logger.LogInformation("Worker ETL cancelado.");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error durante el proceso de extracción ETL.");
                }

                var delaySeconds = Math.Max(1, _workerOptions.RunIntervalSeconds);
                await Task.Delay(TimeSpan.FromSeconds(delaySeconds), stoppingToken);
            }
        }
    }
}
