using Microsoft.Extensions.DependencyInjection;
using SalesAnalysisETL.Application.Interfaces;
using SalesAnalysisETL.Application.Services;

namespace SalesAnalysisETL.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IExtractionService, ExtractionService>();
        return services;
    }
}
