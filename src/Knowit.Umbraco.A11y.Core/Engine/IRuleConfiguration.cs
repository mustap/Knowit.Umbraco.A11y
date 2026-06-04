using Knowit.Umbraco.A11y.Core.Models;

namespace Knowit.Umbraco.A11y.Core.Engine;

/// <summary>
/// Runtime per-rule configuration (FR-11): whether a rule is enabled and an optional severity
/// override. Core defines the contract; the host supplies the values (in this package from the
/// "A11y" appSettings section). Defaults to all-enabled / no overrides.
/// </summary>
public interface IRuleConfiguration
{
    bool IsEnabled(string ruleId);

    Severity? GetSeverityOverride(string ruleId);
}

/// <summary>Default configuration: every rule enabled, no severity overrides.</summary>
public sealed class AllRulesEnabled : IRuleConfiguration
{
    public static readonly AllRulesEnabled Instance = new();

    public bool IsEnabled(string ruleId) => true;

    public Severity? GetSeverityOverride(string ruleId) => null;
}
