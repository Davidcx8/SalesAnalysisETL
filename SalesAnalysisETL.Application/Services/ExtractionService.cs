using Microsoft.Extensions.Logging;
using SalesAnalysisETL.Application.DTOs.Extraction;
using SalesAnalysisETL.Application.Interfaces;
using SalesAnalysisETL.Application.Repositories;

namespace SalesAnalysisETL.Application.Services;

public sealed class ExtractionService : IExtractionService
{
    private readonly ICsvSourceRepository _csvSourceRepository;
    private readonly IApiSourceRepository _apiSourceRepository;
    private readonly IDbSourceRepository _dbSourceRepository;
    private readonly ILogger<ExtractionService> _logger;

    public ExtractionService(
        ICsvSourceRepository csvSourceRepository,
        IApiSourceRepository apiSourceRepository,
        IDbSourceRepository dbSourceRepository,
        ILogger<ExtractionService> logger)
    {
        _csvSourceRepository = csvSourceRepository;
        _apiSourceRepository = apiSourceRepository;
        _dbSourceRepository = dbSourceRepository;
        _logger = logger;
    }

    public async Task<ExtractionSnapshotDto> ExtractAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Iniciando extracción de fuentes CSV, API y SalesAnalysisSystemDB.");

        var ordersTask = _csvSourceRepository.GetOrdersAsync(cancellationToken);
        var orderDetailsTask = _csvSourceRepository.GetOrderDetailsAsync(cancellationToken);
        var customersTask = _apiSourceRepository.GetCustomersAsync(cancellationToken);
        var productsTask = _apiSourceRepository.GetProductsAsync(cancellationToken);
        var historicalSalesTask = _dbSourceRepository.GetHistoricalSalesAsync(cancellationToken);

        await Task.WhenAll(ordersTask, orderDetailsTask, customersTask, productsTask, historicalSalesTask);

        var snapshot = new ExtractionSnapshotDto
        {
            ExecutedAtUtc = DateTime.UtcNow,
            Orders = ordersTask.Result,
            OrderDetails = orderDetailsTask.Result,
            Customers = customersTask.Result,
            Products = productsTask.Result,
            HistoricalSales = historicalSalesTask.Result
        };

        _logger.LogInformation(
            "Extracción finalizada. Orders: {OrdersCount}, OrderDetails: {OrderDetailsCount}, Customers(API): {CustomersCount}, Products(API): {ProductsCount}, HistoricalSales(DB): {HistoricalSalesCount}",
            snapshot.Orders.Count,
            snapshot.OrderDetails.Count,
            snapshot.Customers.Count,
            snapshot.Products.Count,
            snapshot.HistoricalSales.Count);

        return snapshot;
    }
}
