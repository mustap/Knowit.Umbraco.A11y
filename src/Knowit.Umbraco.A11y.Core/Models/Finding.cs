using Knowit.Umbraco.A11y.Core.Wcag;

namespace Knowit.Umbraco.A11y.Core.Models;

/// <summary>
/// A single accessibility result for a page. Carries everything an editor needs to act
/// (REQUIREMENTS FR-04): the WCAG criterion, severity, the affected field/element, a
/// plain-language explanation and a concrete fix suggestion, plus an optional deep-link
/// target so the UI can jump to the offending property (FR-05).
/// </summary>
public sealed record Finding
{
    /// <summary>Stable identifier of the rule that produced this finding.</summary>
    public required string RuleId { get; init; }

    /// <summary>The WCAG success criterion this finding maps to.</summary>
    public required WcagCriterion Criterion { get; init; }

    public required Severity Severity { get; init; }

    public required FindingStatus Status { get; init; }

    /// <summary>Property/field alias the finding belongs to, when known (enables deep-link).</summary>
    public string? FieldAlias { get; init; }

    /// <summary>Short description of the affected element, e.g. an outerHTML snippet or selector.</summary>
    public string? Element { get; init; }

    /// <summary>Plain-language explanation of the problem (not a raw error code).</summary>
    public required string Message { get; init; }

    /// <summary>Concrete, actionable fix suggestion.</summary>
    public string? FixSuggestion { get; init; }

    /// <summary>Optional UI path the editor can follow to reach the offending field.</summary>
    public string? DeepLinkPath { get; init; }
}
