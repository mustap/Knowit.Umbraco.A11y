using Knowit.Umbraco.A11y.Persistence.Dtos;
using Umbraco.Cms.Infrastructure.Scoping;

namespace Knowit.Umbraco.A11y.Persistence.Repositories;

/// <inheritdoc />
public sealed class OverrideRepository : IOverrideRepository
{
    private readonly IScopeProvider _scopeProvider;

    public OverrideRepository(IScopeProvider scopeProvider)
    {
        _scopeProvider = scopeProvider;
    }

    public void Save(OverrideDto dto)
    {
        using var scope = _scopeProvider.CreateScope();
        scope.Database.Insert(dto);
        scope.Complete();
    }

    public bool HasRecentOverride(Guid contentKey, Guid userKey, DateTime sinceUtc)
    {
        using var scope = _scopeProvider.CreateScope();
        const string sql =
            "SELECT COUNT(*) FROM a11yOverride WHERE ContentKey = @0 AND UserKey = @1 AND CreatedUtc >= @2";
        var count = scope.Database.ExecuteScalar<int>(sql, contentKey, userKey, sinceUtc);
        scope.Complete();
        return count > 0;
    }
}
