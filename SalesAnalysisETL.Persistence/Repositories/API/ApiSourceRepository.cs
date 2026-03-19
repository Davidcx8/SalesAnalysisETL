using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using SalesAnalysisETL.Application.Repositories;
using SalesAnalysisETL.Domain.Entities.API;

namespace SalesAnalysisETL.Persistence.Repositories.API;

public sealed class ApiSourceRepository : IApiSourceRepository
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ApiSourceRepository> _logger;

    public ApiSourceRepository(HttpClient httpClient, ILogger<ApiSourceRepository> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<IReadOnlyCollection<CustomerApiEntity>> GetCustomersAsync(CancellationToken cancellationToken)
    {
        var customers = await _httpClient.GetFromJsonAsync<List<CustomerApiEntity>>("api/customers", cancellationToken)
            ?? [];

        _logger.LogInformation("API customers extraído: {Count} registros.", customers.Count);
        return customers;
    }

    public async Task<IReadOnlyCollection<ProductApiEntity>> GetProductsAsync(CancellationToken cancellationToken)
    {
        var products = await _httpClient.GetFromJsonAsync<List<ProductApiEntity>>("api/products", cancellationToken)
            ?? [];

        _logger.LogInformation("API products extraído: {Count} registros.", products.Count);
        return products;
    }
}
