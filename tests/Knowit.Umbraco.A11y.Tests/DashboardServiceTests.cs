using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Persistence.Dtos;
using Knowit.Umbraco.A11y.Persistence.Repositories;
using Knowit.Umbraco.A11y.Services;
using NSubstitute;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Services;
using Xunit;

namespace Knowit.Umbraco.A11y.Tests;

public class DashboardServiceTests
{
    private static IAuditRunRepository EmptyAuditRuns()
    {
        var auditRuns = Substitute.For<IAuditRunRepository>();
        auditRuns.GetRecent(Arg.Any<int>()).Returns([]);
        return auditRuns;
    }

    private static IEntityService Entities(string name = "Home")
    {
        var slim = Substitute.For<IEntitySlim>();
        slim.Name.Returns(name);
        var service = Substitute.For<IEntityService>();
        service.Get(Arg.Any<Guid>(), Arg.Any<UmbracoObjectTypes>()).Returns(slim);
        return service;
    }

    [Fact]
    public void Empty_store_returns_perfect_score_and_no_defects()
    {
        var repo = Substitute.For<IScanResultRepository>();
        repo.GetLatestPerContent().Returns([]);

        var result = new DashboardService(repo, EmptyAuditRuns(), Entities()).GetDashboard();

        Assert.Equal(0, result.PagesScanned);
        Assert.Equal(100, result.AverageScore);
        Assert.Empty(result.BySeverity);
    }

    [Fact]
    public void Aggregates_scores_severities_and_worst_pages()
    {
        var scans = new List<ScanResultDto>
        {
            new() { Id = 1, ContentKey = Guid.NewGuid(), Score = 70 },
            new() { Id = 2, ContentKey = Guid.NewGuid(), Score = 90 },
        };
        var findings = new List<FindingDto>
        {
            new() { ScanResultId = 1, RuleId = "a11y.image.missing-alt", Severity = (int)Severity.Serious, Status = (int)FindingStatus.Fail },
            new() { ScanResultId = 1, RuleId = "a11y.image.missing-alt", Severity = (int)Severity.Serious, Status = (int)FindingStatus.Fail },
            new() { ScanResultId = 2, RuleId = "a11y.link.non-descriptive-text", Severity = (int)Severity.Moderate, Status = (int)FindingStatus.Fail },
            // a manual-review item must not count as a failure
            new() { ScanResultId = 2, RuleId = "a11y.page.language", Severity = (int)Severity.Serious, Status = (int)FindingStatus.NeedsManualReview },
        };

        var repo = Substitute.For<IScanResultRepository>();
        repo.GetLatestPerContent().Returns(scans);
        repo.GetFindingsForScans(Arg.Any<IReadOnlyCollection<int>>()).Returns(findings);

        var result = new DashboardService(repo, EmptyAuditRuns(), Entities()).GetDashboard();

        Assert.Equal(2, result.PagesScanned);
        Assert.Equal(80, result.AverageScore);     // (70 + 90) / 2
        Assert.Equal(3, result.TotalFailures);       // manual-review excluded
        Assert.Equal("Serious", result.BySeverity[0].Key); // most frequent first
        Assert.Equal(2, result.BySeverity[0].Count);
        Assert.Equal(70, result.WorstPages[0].Score); // lowest first
        Assert.Equal("Home", result.WorstPages[0].Name);
    }

    [Fact]
    public void A_page_with_content_model_and_dom_scans_appears_once()
    {
        var key = Guid.NewGuid();
        var scans = new List<ScanResultDto>
        {
            new() { Id = 1, ContentKey = key, Culture = null, ScanType = 0, Score = 100 }, // content-model
            new() { Id = 2, ContentKey = key, Culture = "en-US", ScanType = 1, Score = 61 }, // DOM
        };

        var repo = Substitute.For<IScanResultRepository>();
        repo.GetLatestPerContent().Returns(scans);
        repo.GetFindingsForScans(Arg.Any<IReadOnlyCollection<int>>()).Returns([]);

        var result = new DashboardService(repo, EmptyAuditRuns(), Entities()).GetDashboard();

        Assert.Equal(1, result.PagesScanned);
        Assert.Single(result.WorstPages);
        Assert.Equal(61, result.WorstPages[0].Score); // worst of the two scans
        Assert.Equal(61, result.AverageScore);
    }

    [Fact]
    public void Trend_is_ordered_oldest_to_newest()
    {
        var repo = Substitute.For<IScanResultRepository>();
        repo.GetLatestPerContent().Returns([]);

        var auditRuns = Substitute.For<IAuditRunRepository>();
        // GetRecent returns newest-first; the service reverses for charting.
        auditRuns.GetRecent(Arg.Any<int>()).Returns(new List<AuditRunDto>
        {
            new() { StartedUtc = new DateTime(2026, 6, 2), AverageScore = 90 },
            new() { StartedUtc = new DateTime(2026, 6, 1), AverageScore = 80 },
        });

        var result = new DashboardService(repo, auditRuns, Entities()).GetDashboard();

        Assert.Equal(2, result.Trend.Count);
        Assert.Equal(new DateTime(2026, 6, 1), result.Trend[0].Date);
        Assert.Equal(80, result.Trend[0].AverageScore);
        Assert.Equal(90, result.Trend[1].AverageScore);
    }
}
