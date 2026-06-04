using Knowit.Umbraco.A11y.Configuration;
using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Persistence.Migrations;
using Xunit;

namespace Knowit.Umbraco.A11y.Tests;

/// <summary>
/// Lightweight integration-ish checks that do not boot Umbraco: they assert the package's
/// wiring contracts (migration plan shape, option defaults). Full host-level integration tests
/// (publish gate, real migration run) arrive with those features in P3.
/// </summary>
public class PackageWiringTests
{
    [Fact]
    public void MigrationPlan_has_expected_final_state()
    {
        var plan = new A11yMigrationPlan();
        Assert.Equal(Knowit.Umbraco.A11y.Constants.MigrationPlanName, plan.Name);
        Assert.Equal("a11y-db-finding-wcag", plan.FinalState);
    }

    [Fact]
    public void Options_default_to_safe_warn_only_behaviour()
    {
        var options = new A11yOptions();

        Assert.Equal(PublishGatePolicy.Warn, options.PublishGate);
        Assert.Equal(Severity.Serious, options.BlockThreshold);
        Assert.Equal(string.Empty, options.OverrideUserGroup);
        Assert.Equal(TimeSpan.FromHours(24), options.AuditInterval);
        Assert.Empty(options.Rules);
    }
}
