using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Core.Rules;

namespace Knowit.Umbraco.A11y.Core.Engine;

/// <summary>
/// Default engine: evaluates every registered <see cref="IContentRule"/> against the page and
/// collects the findings. Rule registration/ordering is the responsibility of the composition
/// root (the Umbraco side registers the rule set into DI); Core just runs what it is given.
/// Per-rule configuration (FR-11) is applied here: disabled rules are skipped and severity
/// overrides are applied to their findings.
/// </summary>
public sealed class AccessibilityEngine : IAccessibilityEngine
{
    private readonly IReadOnlyList<IContentRule> _rules;
    private readonly IRuleConfiguration _config;

    public AccessibilityEngine(IEnumerable<IContentRule> rules, IRuleConfiguration? config = null)
    {
        _rules = rules.ToList();
        _config = config ?? AllRulesEnabled.Instance;
    }

    public ScanResult Scan(PageModel page)
    {
        ArgumentNullException.ThrowIfNull(page);

        var context = new RuleContext(page);
        var findings = new List<Finding>();

        foreach (var rule in _rules)
        {
            var ruleId = rule.Descriptor.RuleId;
            if (!_config.IsEnabled(ruleId))
            {
                continue;
            }

            var severityOverride = _config.GetSeverityOverride(ruleId);
            foreach (var finding in rule.Evaluate(context))
            {
                findings.Add(severityOverride is Severity sev
                    ? finding with { Severity = sev }
                    : finding);
            }
        }

        return new ScanResult
        {
            ContentKey = page.ContentKey,
            Culture = page.Culture,
            ScanType = ScanType.ContentModel,
            Findings = findings,
        };
    }
}
