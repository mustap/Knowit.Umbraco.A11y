namespace Knowit.Umbraco.A11y.Models;

/// <summary>API projection of a rule's metadata plus its current configuration state (FR-11).</summary>
public sealed record RuleInfo(
    string RuleId,
    string Title,
    string WcagCriterion,
    string WcagName,
    string WcagLevel,
    string WcagUrl,
    string DefaultSeverity,
    string EffectiveSeverity,
    bool Enabled,
    bool IsAutomatable);
