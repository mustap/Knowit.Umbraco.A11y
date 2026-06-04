using Knowit.Umbraco.A11y.Persistence.Dtos;
using Umbraco.Cms.Infrastructure.Migrations;

namespace Knowit.Umbraco.A11y.Persistence.Migrations;

/// <summary>
/// Creates the package's four tables (ARCHITECTURE.md §4.6). Idempotent: each table is only
/// created if it does not already exist, so re-running the plan is safe.
/// </summary>
public class InitialMigration : AsyncMigrationBase
{
    public InitialMigration(IMigrationContext context) : base(context)
    {
    }

    protected override Task MigrateAsync()
    {
        CreateIfMissing<ScanResultDto>(ScanResultDto.TableName);
        CreateIfMissing<FindingDto>(FindingDto.TableName);
        CreateIfMissing<AuditRunDto>(AuditRunDto.TableName);
        CreateIfMissing<OverrideDto>(OverrideDto.TableName);
        return Task.CompletedTask;
    }

    private void CreateIfMissing<TDto>(string tableName)
    {
        if (TableExists(tableName))
        {
            return;
        }

        Create.Table<TDto>().Do();
    }
}
