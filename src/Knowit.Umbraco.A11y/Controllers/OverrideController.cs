using Asp.Versioning;
using Knowit.Umbraco.A11y.Models;
using Knowit.Umbraco.A11y.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core.Security;

namespace Knowit.Umbraco.A11y.Controllers;

/// <summary>
/// Records an authorised publish-gate override with a justification (FR-07). After a successful
/// override the editor retries the publish; the gate honours the recorded override for a short
/// window. Authorisation is enforced server-side (admin or the configured user group, NFR-06).
/// </summary>
[ApiVersion("1.0")]
[ApiExplorerSettings(GroupName = "Knowit.Umbraco.A11y")]
public class OverrideController : KnowitUmbracoA11yApiControllerBase
{
    private readonly IOverrideService _overrideService;
    private readonly IBackOfficeSecurityAccessor _security;

    public OverrideController(IOverrideService overrideService, IBackOfficeSecurityAccessor security)
    {
        _overrideService = overrideService;
        _security = security;
    }

    /// <summary>Whether the current user may override blocked publishes (drives UI visibility).</summary>
    [HttpGet("override/can")]
    [ProducesResponseType<bool>(StatusCodes.Status200OK)]
    public IActionResult CanOverride()
    {
        var user = _security.BackOfficeSecurity?.CurrentUser;
        return user is null ? Unauthorized() : Ok(_overrideService.IsAuthorised(user));
    }

    /// <summary>Record an override for a content item.</summary>
    [HttpPost("override")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RecordOverride([FromBody] OverrideRequest request)
    {
        var user = _security.BackOfficeSecurity?.CurrentUser;
        if (user is null)
        {
            return Unauthorized();
        }

        return await _overrideService.RecordAsync(request.ContentKey, request.Reason, user) switch
        {
            OverrideOutcome.Recorded => Ok(),
            OverrideOutcome.ReasonRequired => BadRequest("A justification is required."),
            OverrideOutcome.NotAuthorised => Forbid(),
            OverrideOutcome.ContentNotFound => NotFound(),
            _ => StatusCode(StatusCodes.Status500InternalServerError),
        };
    }
}
