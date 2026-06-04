using Umbraco.Cms.Infrastructure.Migrations;

namespace Knowit.Umbraco.A11y.Persistence.Migrations;

/// <summary>
/// The package's migration plan. New migrations are appended with further <c>.To&lt;T&gt;()</c>
/// steps; Umbraco tracks the applied state in the key/value store under the plan name.
/// </summary>
public class A11yMigrationPlan : MigrationPlan
{
    public A11yMigrationPlan() : base(Constants.MigrationPlanName)
    {
        From(string.Empty)
            .To<InitialMigration>("a11y-db-initial")
            .To<AddAuditRunAverageScore>("a11y-db-auditrun-avgscore")
            .To<AddFindingWcagDetails>("a11y-db-finding-wcag");
    }
}
