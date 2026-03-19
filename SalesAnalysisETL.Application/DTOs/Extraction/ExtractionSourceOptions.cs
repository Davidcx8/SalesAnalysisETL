namespace SalesAnalysisETL.Application.DTOs.Extraction;

public sealed class ExtractionSourceOptions
{
    public const string SectionName = "ExtractionSources";

    public string OrdersCsvPath { get; set; } = string.Empty;
    public string OrderDetailsCsvPath { get; set; } = string.Empty;
    public string ApiBaseUrl { get; set; } = string.Empty;
}
