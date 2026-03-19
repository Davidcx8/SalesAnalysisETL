using SalesAnalysisETL.Domain.Entities.CSV;

namespace SalesAnalysisETL.Application.Repositories;

public interface ICsvSourceRepository
{
    Task<IReadOnlyCollection<OrderCsvEntity>> GetOrdersAsync(CancellationToken cancellationToken);
    Task<IReadOnlyCollection<OrderDetailCsvEntity>> GetOrderDetailsAsync(CancellationToken cancellationToken);
}
