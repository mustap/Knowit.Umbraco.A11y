using Knowit.Umbraco.A11y.Persistence.Dtos;
using Umbraco.Cms.Infrastructure.Migrations;

namespace Knowit.Umbraco.A11y.Persistence.Migrations;

/// <summary>
/// Adds the <c>AverageScore</c> column to <c>a11yAuditRun</c> for the score trend (P4).
///
/// Umbraco's migration framework blocks ALTER TABLE on SQLite, so rather than add the column in
/// place we drop and recreate the table. This is safe here because <c>a11yAuditRun</c> only holds
/// scheduled-audit summaries, which are regenerated on the next run — there is no irreplaceable
/// data. Idempotent: skipped once the column exists.
/// </summary>
public class AddAuditRunAverageScore : AsyncMigrationBase
{
    public AddAuditRunAverageScore(IMigrationContext context) : base(context)
    {
        // Each migration step runs in its own scope by default.
    }

    protected override Task MigrateAsync()
    {
        if (ColumnExists(AuditRunDto.TableName, "AverageScore"))
        {
            return Task.CompletedTask;
        }

        if (TableExists(AuditRunDto.TableName))
        {
            Delete.Table(AuditRunDto.TableName).Do();
        }

        Create.Table<AuditRunDto>().Do();
        return Task.CompletedTask;
    }
}
