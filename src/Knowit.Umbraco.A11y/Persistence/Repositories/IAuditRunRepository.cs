using Knowit.Umbraco.A11y.Persistence.Dtos;

namespace Knowit.Umbraco.A11y.Persistence.Repositories;

/// <summary>Stores scheduled-audit run summaries and reads recent runs for the trend (FR-08/FR-09).</summary>
public interface IAuditRunRepository
{
    /// <summary>Insert a run summary and return its new id.</summary>
    int Save(AuditRunDto dto);

    /// <summary>Most recent runs, newest first.</summary>
    IReadOnlyList<AuditRunDto> GetRecent(int limit);
}
