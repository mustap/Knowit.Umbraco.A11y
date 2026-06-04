using Knowit.Umbraco.A11y.Core.Engine;
using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Core.Rules.ContentModel;
using Xunit;

namespace Knowit.Umbraco.A11y.Core.Tests;

public class RuleConfigurationTests
{
    private const string AltRuleId = "a11y.image.missing-alt";

    private static PageModel PageWithBadImage() => new()
    {
        ContentKey = Guid.NewGuid(),
        HtmlFields = [new HtmlField("bodyText", "Body", "<img src=\"/x.jpg\">")],
    };

    private sealed class Config : IRuleConfiguration
    {
        public bool Enabled { get; init; } = true;
        public Severity? Override { get; init; }

        public bool IsEnabled(string ruleId) => Enabled;
        public Severity? GetSeverityOverride(string ruleId) => Override;
    }

    [Fact]
    public void Default_runs_the_rule()
    {
        var engine = new AccessibilityEngine([new MissingAltTextRule()]);
        Assert.Equal(1, engine.Scan(PageWithBadImage()).FailureCount);
    }

    [Fact]
    public void Disabled_rule_is_skipped()
    {
        var engine = new AccessibilityEngine([new MissingAltTextRule()], new Config { Enabled = false });
        Assert.Empty(engine.Scan(PageWithBadImage()).Findings);
    }

    [Fact]
    public void Severity_override_is_applied()
    {
        var engine = new AccessibilityEngine([new MissingAltTextRule()], new Config { Override = Severity.Critical });
        var finding = Assert.Single(engine.Scan(PageWithBadImage()).Findings);
        Assert.Equal(Severity.Critical, finding.Severity); // default is Serious
    }
}
