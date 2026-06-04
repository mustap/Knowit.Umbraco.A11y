using Asp.Versioning;
using Knowit.Umbraco.A11y.Models;
using Knowit.Umbraco.A11y.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Knowit.Umbraco.A11y.Controllers;

/// <summary>Site-wide accessibility aggregates for the dashboard (FR-08).</summary>
[ApiVersion("1.0")]
[ApiExplorerSettings(GroupName = "Knowit.Umbraco.A11y")]
public class DashboardController : KnowitUmbracoA11yApiControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet("dashboard")]
    [ProducesResponseType<DashboardResponse>(StatusCodes.Status200OK)]
    public DashboardResponse GetDashboard() => _dashboardService.GetDashboard();
}
