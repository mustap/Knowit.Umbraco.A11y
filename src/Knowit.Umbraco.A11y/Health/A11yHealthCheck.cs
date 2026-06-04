using Knowit.Umbraco.A11y.Services;
using Umbraco.Cms.Core.HealthChecks;

namespace Knowit.Umbraco.A11y.Health;

/// <summary>
/// Surfaces overall accessibility status in Settings → Health Checks (FR-09): healthy when there
/// are no automatic failures, a warning when there are, info before the first scan.
/// </summary>
[HealthCheck(
    "6f6c2d2e-4f1a-4d2b-9a7c-2f3a9b8c1d44",
    "Accessibility (A11y)",
    Description = "Overall accessibility status across scanned content.",
    Group = "Accessibility")]
public sealed class A11yHealthCheck : HealthCheck
{
    private readonly IDashboardService _dashboard;

    public A11yHealthCheck(IDashboardService dashboard)
    {
        _dashboard = dashboard;
    }

    public override Task<IEnumerable<HealthCheckStatus>> GetStatusAsync()
    {
        var d = _dashboard.GetDashboard();

        HealthCheckStatus status;
        if (d.PagesScanned == 0)
        {
            status = new HealthCheckStatus("No content has been scanned yet.")
            {
                ResultType = StatusResultType.Info,
                Description = "Open content or run the scheduled audit to populate accessibility data.",
            };
        }
        else if (d.TotalFailures == 0)
        {
            status = new HealthCheckStatus($"No accessibility failures across {d.PagesScanned} page(s).")
            {
                ResultType = StatusResultType.Success,
                Description = $"Average score {d.AverageScore}/100.",
            };
        }
        else
        {
            status = new HealthCheckStatus(
                $"{d.TotalFailures} accessibility issue(s) across {d.PagesScanned} page(s).")
            {
                ResultType = StatusResultType.Warning,
                Description = $"Average score {d.AverageScore}/100. See the Accessibility dashboard for details.",
            };
        }

        return Task.FromResult<IEnumerable<HealthCheckStatus>>([status]);
    }

    public override HealthCheckStatus ExecuteAction(HealthCheckAction action) =>
        new("This health check has no actions.") { ResultType = StatusResultType.Info };
}
