using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Persistence.Dtos;

namespace Knowit.Umbraco.A11y.Persistence.Repositories;

/// <summary>Persists and reads accessibility scan results (ARCHITECTURE.md §4.6).</summary>
public interface IScanResultRepository
{
    /// <summary>Persist a scan result and its findings. <paramref name="runBy"/> is the user/source.</summary>
    void Save(ScanResult result, string? runBy);

    /// <summary>
    /// Latest persisted scan per content+culture+scan-type, one row each. Backs the dashboard
    /// aggregates (FR-08); trend history comes in P4.
    /// </summary>
    IReadOnlyList<ScanResultDto> GetLatestPerContent();

    /// <summary>Findings belonging to the given scan results (for dashboard aggregation).</summary>
    IReadOnlyList<FindingDto> GetFindingsForScans(IReadOnlyCollection<int> scanResultIds);
}
