using Asp.Versioning;
using Knowit.Umbraco.A11y.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core.Security;
using Cms = Umbraco.Cms.Core.Constants;

namespace Knowit.Umbraco.A11y.Controllers;

/// <summary>On-demand site-wide audit trigger (FR-09). Restricted to administrators.</summary>
[ApiVersion("1.0")]
[ApiExplorerSettings(GroupName = "Knowit.Umbraco.A11y")]
public class AuditController : KnowitUmbracoA11yApiControllerBase
{
    private readonly IAuditRunner _auditRunner;
    private readonly IBackOfficeSecurityAccessor _security;

    public AuditController(IAuditRunner auditRunner, IBackOfficeSecurityAccessor security)
    {
        _auditRunner = auditRunner;
        _security = security;
    }

    [HttpPost("audit/run")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public IActionResult RunAudit()
    {
        var user = _security.BackOfficeSecurity?.CurrentUser;
        if (user is null)
        {
            return Unauthorized();
        }

        if (!user.Groups.Any(g => g.Alias == Cms.Security.AdminGroupAlias))
        {
            return Forbid();
        }

        var run = _auditRunner.Run();
        return Ok(new { run.PagesScanned, run.TotalFindings, run.AverageScore });
    }
}
