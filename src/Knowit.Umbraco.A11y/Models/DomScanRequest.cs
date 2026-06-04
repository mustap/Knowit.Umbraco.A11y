using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Core.Wcag;

namespace Knowit.Umbraco.A11y.Models;

/// <summary>
/// Results posted back by the client after running the axe-core DOM ruleset against the page
/// preview (FR-03). The client maps each axe violation to a WCAG criterion + severity; the server
/// just normalises and persists them.
/// </summary>
public sealed record DomScanRequest(Guid ContentKey, string? Culture, IReadOnlyList<DomFindingInput> Findings)
{
    /// <summary>Build a Core <see cref="ScanResult"/> (DOM type) from the posted violations.</summary>
    public ScanResult ToScanResult() => new()
    {
        ContentKey = ContentKey,
        Culture = Culture ?? string.Empty,
        ScanType = ScanType.Dom,
        Findings = Findings.Select(f => f.ToFinding()).ToList(),
    };
}

/// <summary>A single axe violation as normalised by the client.</summary>
public sealed record DomFindingInput(
    string RuleId,
    string WcagCriterion,
    string WcagName,
    string WcagLevel,
    string WcagUrl,
    string Severity,
    string Message,
    string? Element,
    string? FixSuggestion)
{
    public Finding ToFinding() => new()
    {
        RuleId = RuleId,
        Criterion = new Core.Wcag.WcagCriterion(WcagCriterion, WcagName, ParseLevel(WcagLevel), WcagUrl),
        Severity = ParseSeverity(Severity),
        Status = FindingStatus.Fail,
        Element = Element,
        Message = Message,
        FixSuggestion = FixSuggestion,
    };

    private static Core.Wcag.WcagLevel ParseLevel(string value) =>
        Enum.TryParse<Core.Wcag.WcagLevel>(value, ignoreCase: true, out var level) ? level : Core.Wcag.WcagLevel.AA;

    private static Severity ParseSeverity(string value) =>
        Enum.TryParse<Severity>(value, ignoreCase: true, out var severity) ? severity : Core.Models.Severity.Moderate;
}
