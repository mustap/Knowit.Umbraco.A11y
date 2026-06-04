using Knowit.Umbraco.A11y.Persistence.Dtos;
using Umbraco.Cms.Infrastructure.Scoping;

namespace Knowit.Umbraco.A11y.Persistence.Repositories;

/// <inheritdoc />
public sealed class AuditRunRepository : IAuditRunRepository
{
    private readonly IScopeProvider _scopeProvider;

    public AuditRunRepository(IScopeProvider scopeProvider)
    {
        _scopeProvider = scopeProvider;
    }

    public int Save(AuditRunDto dto)
    {
        using var scope = _scopeProvider.CreateScope();
        scope.Database.Insert(dto);
        scope.Complete();
        return dto.Id;
    }

    public IReadOnlyList<AuditRunDto> GetRecent(int limit)
    {
        using var scope = _scopeProvider.CreateScope();
        var rows = scope.Database.Fetch<AuditRunDto>(
            "SELECT * FROM a11yAuditRun ORDER BY StartedUtc DESC");
        scope.Complete();
        return rows.Take(limit).ToList();
    }
}
