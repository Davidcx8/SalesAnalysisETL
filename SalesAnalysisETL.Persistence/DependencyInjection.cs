using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SalesAnalysisETL.Application.DTOs.Extraction;
using SalesAnalysisETL.Application.Repositories;
using SalesAnalysisETL.Persistence.Repositories.API;
using SalesAnalysisETL.Persistence.Repositories.CSV;
using SalesAnalysisETL.Persistence.Repositories.DB;
using SalesAnalysisETL.Persistence.Repositories.DW;

namespace SalesAnalysisETL.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistenceServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<ICsvSourceRepository, CsvSourceRepository>();
        services.AddScoped<IDbSourceRepository, DbSourceRepository>();
        services.AddScoped<IDwRepository, DwRepository>();

        services.AddHttpClient<IApiSourceRepository, ApiSourceRepository>((sp, client) =>
        {
            var sourceOptions = sp.GetRequiredService<IOptions<ExtractionSourceOptions>>().Value;
            if (string.IsNullOrWhiteSpace(sourceOptions.ApiBaseUrl))
            {
                throw new InvalidOperationException("La configuración ExtractionSources:ApiBaseUrl es obligatoria.");
            }

            client.BaseAddress = new Uri(sourceOptions.ApiBaseUrl);
            client.Timeout = TimeSpan.FromSeconds(60);
        });

        return services;
    }
}
