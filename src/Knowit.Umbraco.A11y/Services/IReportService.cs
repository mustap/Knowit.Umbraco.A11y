namespace Knowit.Umbraco.A11y.Services;

/// <summary>Builds exportable compliance evidence from the latest persisted scans (FR-10).</summary>
public interface IReportService
{
    /// <summary>CSV of all current findings (one row per finding), with the scan date per row.</summary>
    string BuildFindingsCsv();

    /// <summary>
    /// Date-stamped PDF report: site summary plus per-page findings. <paramref name="backofficeBaseUrl"/>
    /// (e.g. "https://site") makes page names link to the document editor; omit for no page links.
    /// </summary>
    byte[] BuildSummaryPdf(string? backofficeBaseUrl = null);
}
