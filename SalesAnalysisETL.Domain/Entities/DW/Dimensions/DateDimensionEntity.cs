namespace SalesAnalysisETL.Domain.Entities.DW.Dimensions;

public sealed record DateDimensionEntity(
    int DateKey,
    DateTime FullDate,
    int Year,
    int Quarter,
    string QuarterName,
    int Month,
    string MonthName,
    int Week,
    int Day,
    int DayOfWeekNum,
    string DayOfWeekName,
    bool IsWeekend);
