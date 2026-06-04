using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Models;
using Knowit.Umbraco.A11y.Persistence.Repositories;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;

namespace Knowit.Umbraco.A11y.Services;

/// <inheritdoc />
public sealed class DashboardService : IDashboardService
{
    private const int WorstPagesLimit = 10;
    private const int TrendLimit = 30;

    private readonly IScanResultRepository _repository;
    private readonly IAuditRunRepository _auditRuns;
    private readonly IEntityService _entityService;

    public DashboardService(
        IScanResultRepository repository,
        IAuditRunRepository auditRuns,
        IEntityService entityService)
    {
        _repository = repository;
        _auditRuns = auditRuns;
        _entityService = entityService;
    }

    public DashboardResponse GetDashboard()
    {
        var trend = _auditRuns.GetRecent(TrendLimit)
            .Select(r => new TrendPoint(r.StartedUtc, r.AverageScore, r.TotalFindings, r.PagesScanned))
            .Reverse() // GetRecent is newest-first; charts read oldest-to-newest
            .ToList();

        var latest = _repository.GetLatestPerContent();
        if (latest.Count == 0)
        {
            return new DashboardResponse(0, 100, 0, [], [], [], trend);
        }

        var findings = _repository.GetFindingsForScans(latest.Select(r => r.Id).ToList());
        var failures = findings.Where(f => f.Status == (int)FindingStatus.Fail).ToList();

        var bySeverity = failures
            .GroupBy(f => ((Severity)f.Severity).ToString())
            .Select(g => new CountItem(g.Key, g.Count()))
            .OrderByDescending(c => c.Count)
            .ToList();

        var byRule = failures
            .GroupBy(f => f.RuleId)
            .Select(g => new CountItem(g.Key, g.Count()))
            .OrderByDescending(c => c.Count)
            .ToList();

        // Collapse to one entry per content: a page may have both a content-model and a DOM scan
        // (and per-culture scans); the dashboard reports each page once using its worst score.
        var perPage = latest
            .GroupBy(r => r.ContentKey)
            .Select(g => g.OrderBy(r => r.Score).First())
            .ToList();

        var worstPages = perPage
            .OrderBy(r => r.Score)
            .Take(WorstPagesLimit)
            .Select(r => new WorstPage(r.ContentKey, ResolveName(r.ContentKey), r.Culture, r.Score))
            .ToList();

        var pagesScanned = perPage.Count;
        var averageScore = (int)Math.Round(perPage.Average(r => r.Score));

        return new DashboardResponse(
            pagesScanned, averageScore, failures.Count, bySeverity, byRule, worstPages, trend);
    }

    /// <summary>Lightweight name lookup; falls back to the key if the entity is gone.</summary>
    private string ResolveName(Guid contentKey)
    {
        var entity = _entityService.Get(contentKey, UmbracoObjectTypes.Document);
        return string.IsNullOrWhiteSpace(entity?.Name) ? contentKey.ToString() : entity!.Name!;
    }
}
