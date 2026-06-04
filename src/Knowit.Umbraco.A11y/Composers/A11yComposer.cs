using Knowit.Umbraco.A11y.Adapters;
using Knowit.Umbraco.A11y.Configuration;
using Knowit.Umbraco.A11y.Core.Engine;
using Knowit.Umbraco.A11y.Core.Rules;
using Knowit.Umbraco.A11y.Core.Rules.ContentModel;
using Knowit.Umbraco.A11y.Gating;
using Knowit.Umbraco.A11y.Jobs;
using Knowit.Umbraco.A11y.Persistence.Migrations;
using Knowit.Umbraco.A11y.Persistence.Repositories;
using Knowit.Umbraco.A11y.Services;
using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Extensions;

namespace Knowit.Umbraco.A11y.Composers;

/// <summary>
/// Composition root for the package: binds options, registers the dependency-free rules
/// engine + rule set, and wires the startup migration handler. The Swagger/API wiring lives
/// in <see cref="KnowitUmbracoA11yApiComposer"/> (kept separate so API concerns stay grouped).
/// </summary>
public sealed class A11yComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        // FR-11: options bound from the "A11y" appSettings section.
        builder.Services.Configure<A11yOptions>(builder.Config.GetSection(Constants.ConfigSection));

        // The content-model rule set (Core). Each rule is a singleton — stateless and thread-safe.
        builder.Services.AddSingleton<IContentRule, MissingAltTextRule>();
        builder.Services.AddSingleton<IContentRule, PoorAltTextRule>();
        builder.Services.AddSingleton<IContentRule, NonDescriptiveLinkTextRule>();
        builder.Services.AddSingleton<IContentRule, EmptyHeadingRule>();
        builder.Services.AddSingleton<IContentRule, HeadingOrderRule>();
        builder.Services.AddSingleton<IContentRule, TableHeaderRule>();
        builder.Services.AddSingleton<IContentRule, LanguageOfPageRule>();

        // Per-rule configuration (FR-11) from appSettings, then the shared engine
        // (Decision D1: server-side canonical rules) which consults it.
        builder.Services.AddSingleton<IRuleConfiguration, A11yRuleConfiguration>();
        builder.Services.AddSingleton<IAccessibilityEngine, AccessibilityEngine>();

        // Content adapter + scan service (used by the workspace-view API, the gate and the audit).
        builder.Services.AddSingleton<IContentModelFactory, ContentModelFactory>();
        builder.Services.AddSingleton<IPageScanService, PageScanService>();

        // Persistence repositories.
        builder.Services.AddSingleton<IScanResultRepository, ScanResultRepository>();
        builder.Services.AddSingleton<IOverrideRepository, OverrideRepository>();
        builder.Services.AddSingleton<IAuditRunRepository, AuditRunRepository>();

        // Site-wide audit: shared runner used by the scheduled job and the on-demand trigger (FR-09).
        builder.Services.AddSingleton<IAuditRunner, AuditRunner>();
        builder.Services.AddRecurringBackgroundJob<A11yAuditJob>();

        // Override flow (FR-07).
        builder.Services.AddSingleton<IOverrideService, OverrideService>();

        // Dashboard aggregates (FR-08).
        builder.Services.AddSingleton<IDashboardService, DashboardService>();

        // Report export (FR-10).
        builder.Services.AddSingleton<IReportService, ReportService>();

        // Publish gate (FR-06/FR-07).
        builder.AddNotificationHandler<ContentPublishingNotification, A11yPublishGateHandler>();

        // Create the package's tables on startup (idempotent).
        builder.AddNotificationAsyncHandler<UmbracoApplicationStartingNotification, A11yMigrationHandler>();
    }
}
