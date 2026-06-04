using Knowit.Umbraco.A11y.Persistence.Dtos;
using Umbraco.Cms.Infrastructure.Migrations;

namespace Knowit.Umbraco.A11y.Persistence.Migrations;

/// <summary>
/// Adds WcagName / WcagLevel / WcagUrl to <c>a11yFinding</c> so reports can show the full WCAG
/// criterion and link to it. Umbraco blocks ALTER TABLE on SQLite, so the table is recreated;
/// findings are regenerable (re-run a scan / the audit to repopulate). Idempotent.
/// </summary>
public class AddFindingWcagDetails : AsyncMigrationBase
{
    public AddFindingWcagDetails(IMigrationContext context) : base(context)
    {
    }

    protected override Task MigrateAsync()
    {
        if (ColumnExists(FindingDto.TableName, "WcagUrl"))
        {
            return Task.CompletedTask;
        }

        if (TableExists(FindingDto.TableName))
        {
            Delete.Table(FindingDto.TableName).Do();
        }

        Create.Table<FindingDto>().Do();
        return Task.CompletedTask;
    }
}
