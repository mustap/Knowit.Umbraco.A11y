using Asp.Versioning;
using Knowit.Umbraco.A11y.Core.Engine;
using Knowit.Umbraco.A11y.Core.Rules;
using Knowit.Umbraco.A11y.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Knowit.Umbraco.A11y.Controllers;

/// <summary>
/// Read-only endpoint exposing the registered rule set, its WCAG mapping and current configuration
/// (enabled state + effective severity, FR-11). Backs the "Accessibility rules" reference view.
/// </summary>
[ApiVersion("1.0")]
[ApiExplorerSettings(GroupName = "Knowit.Umbraco.A11y")]
public class RulesController : KnowitUmbracoA11yApiControllerBase
{
    private readonly IEnumerable<IContentRule> _rules;
    private readonly IRuleConfiguration _config;

    public RulesController(IEnumerable<IContentRule> rules, IRuleConfiguration config)
    {
        _rules = rules;
        _config = config;
    }

    [HttpGet("rules")]
    [ProducesResponseType<IEnumerable<RuleInfo>>(StatusCodes.Status200OK)]
    public IEnumerable<RuleInfo> GetRules() => _rules
        .Select(r => r.Descriptor)
        .Select(d => new RuleInfo(
            RuleId: d.RuleId,
            Title: d.Title,
            WcagCriterion: d.Criterion.Number,
            WcagName: d.Criterion.Name,
            WcagLevel: d.Criterion.Level.ToString(),
            WcagUrl: d.Criterion.Url,
            DefaultSeverity: d.DefaultSeverity.ToString(),
            EffectiveSeverity: (_config.GetSeverityOverride(d.RuleId) ?? d.DefaultSeverity).ToString(),
            Enabled: _config.IsEnabled(d.RuleId),
            IsAutomatable: d.IsAutomatable))
        .OrderBy(r => r.WcagCriterion);
}
