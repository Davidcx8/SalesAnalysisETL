namespace SalesAnalysisETL.WorkerServiceDW;

public sealed class WorkerOptions
{
    public const string SectionName = "Worker";

    public int RunIntervalSeconds { get; set; } = 300;
}
