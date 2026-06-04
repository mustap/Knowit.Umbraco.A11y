using Asp.Versioning;
using Knowit.Umbraco.A11y.Models;
using Knowit.Umbraco.A11y.Persistence.Repositories;
using Knowit.Umbraco.A11y.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core.Services;

namespace Knowit.Umbraco.A11y.Controllers;

/// <summary>
/// Runs the content-model checks for a content item and returns the findings. Backing API for
/// the workspace view (FR-01/FR-02). Read-only and authenticated via the management API.
/// </summary>
[ApiVersion("1.0")]
[ApiExplorerSettings(GroupName = "Knowit.Umbraco.A11y")]
public class ScanController : KnowitUmbracoA11yApiControllerBase
{
    private readonly IPageScanService _scanService;
    private readonly IScanResultRepository _scanResults;
    private readonly IContentService _contentService;

    public ScanController(
        IPageScanService scanService,
        IScanResultRepository scanResults,
        IContentService contentService)
    {
        _scanService = scanService;
        _scanResults = scanResults;
        _contentService = contentService;
    }

    /// <summary>Content-model scan for a single content item, optionally for a specific culture.</summary>
    [HttpGet("scan/{contentKey:guid}")]
    [ProducesResponseType<ScanResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult ScanContent(Guid contentKey, [FromQuery] string? culture = null)
    {
        var result = _scanService.ScanContent(contentKey, culture);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(ScanResponse.From(result));
    }

    /// <summary>Persist the results of a client-run full-page (axe-core) DOM scan (FR-03).</summary>
    [HttpPost("scan/dom")]
    [ProducesResponseType<ScanResponse>(StatusCodes.Status200OK)]
    public IActionResult PersistDomScan([FromBody] DomScanRequest request)
    {
        // Cap the payload so a malformed/hostile client can't bloat the database; a real axe run
        // never produces this many violations.
        const int maxFindings = 500;
        var trimmed = request.Findings.Count > maxFindings
            ? request with { Findings = request.Findings.Take(maxFindings).ToList() }
            : request;

        // Normalise culture the same way the content-model path does, so a DOM scan and a
        // content-model scan of the same (invariant) page agree and don't appear as two pages.
        var content = _contentService.GetById(trimmed.ContentKey);
        var culture = content is not null && trimmed.Culture is not null &&
                      content.AvailableCultures.Contains(trimmed.Culture, StringComparer.OrdinalIgnoreCase)
            ? trimmed.Culture
            : null;

        var result = trimmed.ToScanResult() with { Culture = culture ?? string.Empty };
        _scanResults.Save(result, "full-page-scan");
        return Ok(ScanResponse.From(result));
    }
}
