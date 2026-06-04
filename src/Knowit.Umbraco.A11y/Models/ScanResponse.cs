using Knowit.Umbraco.A11y.Core.Models;

namespace Knowit.Umbraco.A11y.Models;

/// <summary>API projection of a scan result for a content item.</summary>
public sealed record ScanResponse(
    Guid ContentKey,
    string Culture,
    string ScanType,
    int Score,
    int FailureCount,
    IReadOnlyList<FindingResponse> Findings)
{
    public static ScanResponse From(ScanResult result) => new(
        ContentKey: result.ContentKey,
        Culture: result.Culture,
        ScanType: result.ScanType.ToString(),
        Score: result.Score,
        FailureCount: result.FailureCount,
        Findings: result.Findings.Select(FindingResponse.From).ToList());
}

/// <summary>API projection of a single finding (FR-04/FR-05).</summary>
public sealed record FindingResponse(
    string RuleId,
    string WcagCriterion,
    string WcagName,
    string WcagLevel,
    string WcagUrl,
    string Severity,
    string Status,
    string? FieldAlias,
    string? Element,
    string Message,
    string? FixSuggestion,
    string? DeepLinkPath)
{
    public static FindingResponse From(Finding f) => new(
        RuleId: f.RuleId,
        WcagCriterion: f.Criterion.Number,
        WcagName: f.Criterion.Name,
        WcagLevel: f.Criterion.Level.ToString(),
        WcagUrl: f.Criterion.Url,
        Severity: f.Severity.ToString(),
        Status: f.Status.ToString(),
        FieldAlias: f.FieldAlias,
        Element: f.Element,
        Message: f.Message,
        FixSuggestion: f.FixSuggestion,
        DeepLinkPath: f.DeepLinkPath);
}
