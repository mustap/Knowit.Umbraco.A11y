using Knowit.Umbraco.A11y.Core.Engine;
using Knowit.Umbraco.A11y.Core.Models;
using Microsoft.Extensions.Options;

namespace Knowit.Umbraco.A11y.Configuration;

/// <summary>
/// Supplies per-rule configuration (FR-11) to the Core engine from the "A11y" appSettings section.
/// Uses <see cref="IOptionsMonitor{T}"/> so changes to <c>appsettings.json</c> take effect without
/// a restart. Rules absent from config are enabled with their default severity.
/// </summary>
public sealed class A11yRuleConfiguration : IRuleConfiguration
{
    private readonly IOptionsMonitor<A11yOptions> _options;

    public A11yRuleConfiguration(IOptionsMonitor<A11yOptions> options)
    {
        _options = options;
    }

    public bool IsEnabled(string ruleId) =>
        !_options.CurrentValue.Rules.TryGetValue(ruleId, out var option) || option.Enabled;

    public Severity? GetSeverityOverride(string ruleId) =>
        _options.CurrentValue.Rules.TryGetValue(ruleId, out var option) ? option.Severity : null;
}
