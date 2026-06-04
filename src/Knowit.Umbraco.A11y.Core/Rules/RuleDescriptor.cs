using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Core.Wcag;

namespace Knowit.Umbraco.A11y.Core.Rules;

/// <summary>
/// Static metadata describing a rule. The registry of descriptors is the single source of
/// truth that maps each rule to its WCAG criterion, default severity and whether it is an
/// automatic check or a manual-review prompt (REQUIREMENTS §7). Severity/enabled state is
/// configurable at runtime (FR-11); this carries the defaults.
/// </summary>
/// <param name="RuleId">Stable, unique rule identifier, e.g. "a11y.image.missing-alt".</param>
/// <param name="Title">Short human title.</param>
/// <param name="Criterion">The WCAG success criterion this rule maps to.</param>
/// <param name="DefaultSeverity">Severity applied to findings unless overridden by config.</param>
/// <param name="IsAutomatable">
/// True for rules that produce <see cref="FindingStatus.Fail"/>/<see cref="FindingStatus.Pass"/>;
/// false for rules that can only emit <see cref="FindingStatus.NeedsManualReview"/>.
/// </param>
public sealed record RuleDescriptor(
    string RuleId,
    string Title,
    WcagCriterion Criterion,
    Severity DefaultSeverity,
    bool IsAutomatable = true);
