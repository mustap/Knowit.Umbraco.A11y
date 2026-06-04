using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Migrations;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade;

namespace Knowit.Umbraco.A11y.Persistence.Migrations;

/// <summary>
/// Runs the A11y migration plan on application start, so the package's tables exist as soon
/// as it is installed (ARCHITECTURE.md §4.6). Uses <see cref="ICoreScopeProvider"/> per the
/// U14+ <see cref="Upgrader"/> signature.
/// </summary>
public sealed class A11yMigrationHandler : INotificationAsyncHandler<UmbracoApplicationStartingNotification>
{
    private readonly ICoreScopeProvider _scopeProvider;
    private readonly IMigrationPlanExecutor _migrationPlanExecutor;
    private readonly IKeyValueService _keyValueService;
    private readonly IRuntimeState _runtimeState;
    private readonly ILogger<A11yMigrationHandler> _logger;

    public A11yMigrationHandler(
        ICoreScopeProvider scopeProvider,
        IMigrationPlanExecutor migrationPlanExecutor,
        IKeyValueService keyValueService,
        IRuntimeState runtimeState,
        ILogger<A11yMigrationHandler> logger)
    {
        _scopeProvider = scopeProvider;
        _migrationPlanExecutor = migrationPlanExecutor;
        _keyValueService = keyValueService;
        _runtimeState = runtimeState;
        _logger = logger;
    }

    public async Task HandleAsync(UmbracoApplicationStartingNotification notification, CancellationToken cancellationToken)
    {
        // Only run once the install/upgrade pipeline has reached a runnable state.
        if (_runtimeState.Level < RuntimeLevel.Run)
        {
            return;
        }

        try
        {
            var upgrader = new Upgrader(new A11yMigrationPlan());
            await upgrader.ExecuteAsync(_migrationPlanExecutor, _scopeProvider, _keyValueService);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[A11y] Failed to run database migrations.");
        }
    }
}
