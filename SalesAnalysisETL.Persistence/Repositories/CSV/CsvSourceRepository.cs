using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SalesAnalysisETL.Application.DTOs.Extraction;
using SalesAnalysisETL.Application.Repositories;
using SalesAnalysisETL.Domain.Entities.CSV;

namespace SalesAnalysisETL.Persistence.Repositories.CSV;

public sealed class CsvSourceRepository : ICsvSourceRepository
{
    private readonly ExtractionSourceOptions _options;
    private readonly ILogger<CsvSourceRepository> _logger;

    public CsvSourceRepository(IOptions<ExtractionSourceOptions> options, ILogger<CsvSourceRepository> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task<IReadOnlyCollection<OrderCsvEntity>> GetOrdersAsync(CancellationToken cancellationToken)
    {
        ValidateFilePath(_options.OrdersCsvPath, nameof(_options.OrdersCsvPath));
        var lines = await File.ReadAllLinesAsync(_options.OrdersCsvPath, cancellationToken);

        var results = new List<OrderCsvEntity>(Math.Max(0, lines.Length - 1));
        foreach (var line in lines.Skip(1))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var columns = line.Split(',', StringSplitOptions.TrimEntries);
            if (columns.Length < 4)
            {
                _logger.LogWarning("Línea inválida en orders.csv: {Line}", line);
                continue;
            }

            if (!int.TryParse(columns[0], out var orderId))
            {
                _logger.LogWarning("OrderID inválido en orders.csv: {Line}", line);
                continue;
            }

            if (!DateTime.TryParse(columns[2], CultureInfo.InvariantCulture, DateTimeStyles.None, out var orderDate))
            {
                _logger.LogWarning("OrderDate inválida en orders.csv: {Line}", line);
                continue;
            }

            results.Add(new OrderCsvEntity(orderId, columns[1], orderDate, columns[3]));
        }

        _logger.LogInformation("CSV orders extraído: {Count} registros.", results.Count);
        return results;
    }

    public async Task<IReadOnlyCollection<OrderDetailCsvEntity>> GetOrderDetailsAsync(CancellationToken cancellationToken)
    {
        ValidateFilePath(_options.OrderDetailsCsvPath, nameof(_options.OrderDetailsCsvPath));
        var lines = await File.ReadAllLinesAsync(_options.OrderDetailsCsvPath, cancellationToken);

        var results = new List<OrderDetailCsvEntity>(Math.Max(0, lines.Length - 1));
        foreach (var line in lines.Skip(1))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var columns = line.Split(',', StringSplitOptions.TrimEntries);
            if (columns.Length < 4)
            {
                _logger.LogWarning("Línea inválida en order_details.csv: {Line}", line);
                continue;
            }

            if (!int.TryParse(columns[0], out var orderId) ||
                !int.TryParse(columns[1], out var productId) ||
                !int.TryParse(columns[2], out var quantity) ||
                !decimal.TryParse(columns[3], NumberStyles.Any, CultureInfo.InvariantCulture, out var totalPrice))
            {
                _logger.LogWarning("Valores inválidos en order_details.csv: {Line}", line);
                continue;
            }

            results.Add(new OrderDetailCsvEntity(orderId, productId, quantity, totalPrice));
        }

        _logger.LogInformation("CSV order_details extraído: {Count} registros.", results.Count);
        return results;
    }

    private static void ValidateFilePath(string filePath, string optionName)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new InvalidOperationException($"La opción de configuración '{optionName}' es obligatoria.");
        }

        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"No se encontró el archivo CSV configurado: {filePath}", filePath);
        }
    }
}
