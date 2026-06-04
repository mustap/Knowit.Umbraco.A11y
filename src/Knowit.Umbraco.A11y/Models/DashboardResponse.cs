namespace Knowit.Umbraco.A11y.Models;

/// <summary>Site-wide accessibility aggregates for the dashboard (FR-08). Trend is added in P4.</summary>
public sealed record DashboardResponse(
    int PagesScanned,
    int AverageScore,
    int TotalFailures,
    IReadOnlyList<CountItem> BySeverity,
    IReadOnlyList<CountItem> ByRule,
    IReadOnlyList<WorstPage> WorstPages,
    IReadOnlyList<TrendPoint> Trend);

public sealed record CountItem(string Key, int Count);

public sealed record WorstPage(Guid ContentKey, string Name, string? Culture, int Score);

/// <summary>One scheduled-audit run, oldest-to-newest for charting (FR-08 trend).</summary>
public sealed record TrendPoint(DateTime Date, int AverageScore, int TotalFindings, int PagesScanned);
