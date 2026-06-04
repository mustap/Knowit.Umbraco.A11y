using Knowit.Umbraco.A11y.Persistence.Dtos;

namespace Knowit.Umbraco.A11y.Persistence.Repositories;

/// <summary>Stores and queries publish-gate override records (FR-07 evidence).</summary>
public interface IOverrideRepository
{
    void Save(OverrideDto dto);

    /// <summary>True if the user recorded an override for this content at or after <paramref name="sinceUtc"/>.</summary>
    bool HasRecentOverride(Guid contentKey, Guid userKey, DateTime sinceUtc);
}
