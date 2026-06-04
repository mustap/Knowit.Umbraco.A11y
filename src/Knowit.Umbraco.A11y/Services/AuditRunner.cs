using Knowit.Umbraco.A11y.Persistence.Dtos;
using Knowit.Umbraco.A11y.Persistence.Repositories;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Services;

namespace Knowit.Umbraco.A11y.Services;

/// <inheritdoc />
public sealed class AuditRunner : IAuditRunner
{
    private const int PageSize = 100;

    private readonly IContentService _contentService;
    private readonly IPageScanService _scanService;
    private readonly IScanResultRepository _scanResults;
    private readonly IAuditRunRepository _auditRuns;
    private readonly ILogger<AuditRunner> _logger;

    public AuditRunner(
        IContentService contentService,
        IPageScanService scanService,
        IScanResultRepository scanResults,
        IAuditRunRepository auditRuns,
        ILogger<AuditRunner> logger)
    {
        _contentService = contentService;
        _scanService = scanService;
        _scanResults = scanResults;
        _auditRuns = auditRuns;
        _logger = logger;
    }

    public AuditRunDto Run()
    {
        var started = DateTime.UtcNow;
        var pagesScanned = 0;
        var totalFindings = 0;
        long scoreSum = 0;

        long page = 0;
        long total;
        do
        {
            var batch = _contentService.GetPagedDescendants(
                global::Umbraco.Cms.Core.Constants.System.Root, page, PageSize, out total,
                filter: null, ordering: Ordering.By("Path"));

            foreach (var content in batch)
            {
                if (!content.Published)
                {
                    continue;
                }

                var cultures = content.PublishedCultures.Cast<string?>().ToList();
                if (cultures.Count == 0)
                {
                    cultures.Add(null); // invariant
                }

                foreach (var culture in cultures)
                {
                    var result = _scanService.ScanContentItem(content, culture);
                    _scanResults.Save(result, "scheduled-audit");
                    pagesScanned++;
                    totalFindings += result.FailureCount;
                    scoreSum += result.Score;
                }
            }

            page++;
        }
        while (page * PageSize < total);

        var run = new AuditRunDto
        {
            StartedUtc = started,
            FinishedUtc = DateTime.UtcNow,
            PagesScanned = pagesScanned,
            TotalFindings = totalFindings,
            AverageScore = pagesScanned > 0 ? (int)(scoreSum / pagesScanned) : 100,
        };
        _auditRuns.Save(run);

        _logger.LogInformation(
            "[A11y] Audit complete: {Pages} pages, {Findings} findings, avg score {Score}.",
            run.PagesScanned, run.TotalFindings, run.AverageScore);

        return run;
    }
}
