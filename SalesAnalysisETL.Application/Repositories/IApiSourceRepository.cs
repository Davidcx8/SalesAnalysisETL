using SalesAnalysisETL.Domain.Entities.API;

namespace SalesAnalysisETL.Application.Repositories;

public interface IApiSourceRepository
{
    Task<IReadOnlyCollection<CustomerApiEntity>> GetCustomersAsync(CancellationToken cancellationToken);
    Task<IReadOnlyCollection<ProductApiEntity>> GetProductsAsync(CancellationToken cancellationToken);
}
