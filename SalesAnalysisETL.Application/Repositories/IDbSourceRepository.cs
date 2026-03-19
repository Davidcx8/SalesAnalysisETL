using SalesAnalysisETL.Domain.Entities.DB;

namespace SalesAnalysisETL.Application.Repositories;

public interface IDbSourceRepository
{
    Task<IReadOnlyCollection<HistoricalSaleDbEntity>> GetHistoricalSalesAsync(CancellationToken cancellationToken);
}
