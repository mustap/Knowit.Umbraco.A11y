using System.Globalization;
using System.Text;
using Asp.Versioning;
using Knowit.Umbraco.A11y.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Knowit.Umbraco.A11y.Controllers;

/// <summary>Exportable compliance evidence (FR-10). Date-stamped in the filename.</summary>
[ApiVersion("1.0")]
[ApiExplorerSettings(GroupName = "Knowit.Umbraco.A11y")]
public class ExportController : KnowitUmbracoA11yApiControllerBase
{
    private readonly IReportService _reportService;

    public ExportController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("export/csv")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult ExportCsv()
    {
        var csv = _reportService.BuildFindingsCsv();
        var date = DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        // UTF-8 BOM so Excel opens it with the correct encoding.
        var bytes = new byte[] { 0xEF, 0xBB, 0xBF }.Concat(Encoding.UTF8.GetBytes(csv)).ToArray();
        return File(bytes, "text/csv", $"a11y-findings-{date}.csv");
    }

    [HttpGet("export/pdf")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult ExportPdf()
    {
        // Absolute base so page names in the PDF link back to the document editor.
        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var pdf = _reportService.BuildSummaryPdf(baseUrl);
        var date = DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return File(pdf, "application/pdf", $"a11y-report-{date}.pdf");
    }
}
