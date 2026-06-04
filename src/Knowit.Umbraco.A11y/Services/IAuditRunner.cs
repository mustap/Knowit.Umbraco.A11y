using Knowit.Umbraco.A11y.Persistence.Dtos;

namespace Knowit.Umbraco.A11y.Services;

/// <summary>
/// Runs a site-wide audit: scans all published content, persists results and records an
/// <c>a11yAuditRun</c> summary. Shared by the scheduled job (FR-09) and the on-demand trigger.
/// </summary>
public interface IAuditRunner
{
    /// <summary>Run the audit now and return the persisted run summary.</summary>
    AuditRunDto Run();
}
