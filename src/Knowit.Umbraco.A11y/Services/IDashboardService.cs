using Knowit.Umbraco.A11y.Models;

namespace Knowit.Umbraco.A11y.Services;

/// <summary>Computes the site-wide dashboard aggregates from the latest persisted scans (FR-08).</summary>
public interface IDashboardService
{
    DashboardResponse GetDashboard();
}
