using Knowit.Umbraco.A11y.Configuration;
using Knowit.Umbraco.A11y.Services;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Infrastructure.BackgroundJobs;

namespace Knowit.Umbraco.A11y.Jobs;

/// <summary>
/// Scheduled site-wide audit (FR-09). Delegates to <see cref="IAuditRunner"/> (shared with the
/// on-demand trigger). Runs only on the scheduling server in a load-balanced setup.
/// </summary>
public sealed class A11yAuditJob : IRecurringBackgroundJob
{
    private readonly IOptions<A11yOptions> _options;
    private readonly IAuditRunner _auditRunner;

    public A11yAuditJob(IOptions<A11yOptions> options, IAuditRunner auditRunner)
    {
        _options = options;
        _auditRunner = auditRunner;
    }

    public TimeSpan Period => _options.Value.AuditInterval;

    public TimeSpan Delay => TimeSpan.FromMinutes(1);

    public ServerRole[] ServerRoles => [ServerRole.Single, ServerRole.SchedulingPublisher];

    // Required by the interface; the period is read from options, so nothing raises this.
    public event EventHandler? PeriodChanged { add { } remove { } }

    public Task RunJobAsync()
    {
        _auditRunner.Run();
        return Task.CompletedTask;
    }
}
