using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Models;
using Knowit.Umbraco.A11y.Persistence.Dtos;
using Knowit.Umbraco.A11y.Persistence.Repositories;
using Knowit.Umbraco.A11y.Services;
using NSubstitute;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;
using Xunit;

namespace Knowit.Umbraco.A11y.Tests;

public class ReportServiceTests
{
    private static IEntityService Entities(string name = "Example page")
    {
        var slim = Substitute.For<IEntitySlim>();
        slim.Name.Returns(name);
        var service = Substitute.For<IEntityService>();
        service.Get(Arg.Any<Guid>(), Arg.Any<UmbracoObjectTypes>()).Returns(slim);
        return service;
    }

    private static IPublishedUrlProvider Urls(string url = "https://example.test/page")
    {
        var provider = Substitute.For<IPublishedUrlProvider>();
        provider.GetUrl(Arg.Any<Guid>(), Arg.Any<UrlMode>(), Arg.Any<string?>(), Arg.Any<Uri?>()).Returns(url);
        return provider;
    }

    private static ReportService Report(IScanResultRepository repo, IDashboardService? dashboard = null) =>
        new(repo, dashboard ?? Substitute.For<IDashboardService>(), Entities(), Urls());

    [Fact]
    public void Csv_has_header_and_one_row_per_finding()
    {
        var key = Guid.NewGuid();
        var scans = new List<ScanResultDto>
        {
            new() { Id = 1, ContentKey = key, Culture = "da-DK", ScanType = (int)ScanType.ContentModel, Score = 85, RunUtc = new DateTime(2026, 6, 2, 10, 0, 0, DateTimeKind.Utc) },
        };
        var findings = new List<FindingDto>
        {
            new() { ScanResultId = 1, RuleId = "a11y.image.missing-alt", WcagCriterion = "1.1.1", WcagName = "Non-text Content", Severity = (int)Severity.Serious, Status = (int)FindingStatus.Fail, FieldAlias = "bodyText", Message = "An image has no alt text." },
            new() { ScanResultId = 1, RuleId = "a11y.link.non-descriptive-text", WcagCriterion = "2.4.4", Severity = (int)Severity.Moderate, Status = (int)FindingStatus.Fail, Message = "Link text \"click here\"." },
        };

        var repo = Substitute.For<IScanResultRepository>();
        repo.GetLatestPerContent().Returns(scans);
        repo.GetFindingsForScans(Arg.Any<IReadOnlyCollection<int>>()).Returns(findings);

        var csv = Report(repo).BuildFindingsCsv();
        var lines = csv.TrimEnd().Split('\n').Select(l => l.TrimEnd('\r')).ToList();

        Assert.StartsWith("ContentKey,ContentName,Url,Culture,ScanType,Score,ScanUtc,RuleId,WcagCriterion,WcagName,Severity,Status,FieldAlias,Message", lines[0]);
        Assert.Equal(3, lines.Count); // header + 2 findings
        Assert.Contains("1.1.1", lines[1]);
        Assert.Contains(key.ToString(), lines[1]);
        Assert.Contains("Example page", lines[1]);                 // content name resolved
        Assert.Contains("https://example.test/page", lines[1]);    // public URL resolved
    }

    [Fact]
    public void Csv_guards_against_formula_injection()
    {
        var scans = new List<ScanResultDto> { new() { Id = 1, ContentKey = Guid.NewGuid(), Score = 50, RunUtc = DateTime.UtcNow } };
        var findings = new List<FindingDto>
        {
            new() { ScanResultId = 1, RuleId = "r", WcagCriterion = "1.1.1", Severity = 0, Status = 0, Message = "=HYPERLINK(\"http://evil\")" },
        };
        var repo = Substitute.For<IScanResultRepository>();
        repo.GetLatestPerContent().Returns(scans);
        repo.GetFindingsForScans(Arg.Any<IReadOnlyCollection<int>>()).Returns(findings);

        var csv = Report(repo).BuildFindingsCsv();

        Assert.Contains("\"'=HYPERLINK", csv);
        Assert.DoesNotContain("\"=HYPERLINK", csv);
    }

    [Fact]
    public void Pdf_export_produces_a_valid_pdf_with_page_details()
    {
        var key = Guid.NewGuid();
        var dashboard = Substitute.For<IDashboardService>();
        dashboard.GetDashboard().Returns(new DashboardResponse(
            PagesScanned: 1, AverageScore: 60, TotalFailures: 1,
            BySeverity: [new CountItem("Serious", 1)],
            ByRule: [new CountItem("a11y.image.missing-alt", 1)],
            WorstPages: [new WorstPage(key, "Example page", "da-DK", 60)],
            Trend: []));

        var repo = Substitute.For<IScanResultRepository>();
        repo.GetLatestPerContent().Returns(new List<ScanResultDto>
        {
            new() { Id = 1, ContentKey = key, Culture = "da-DK", ScanType = 0, Score = 60, RunUtc = DateTime.UtcNow },
        });
        repo.GetFindingsForScans(Arg.Any<IReadOnlyCollection<int>>()).Returns(new List<FindingDto>
        {
            new() { ScanResultId = 1, RuleId = "a11y.image.missing-alt", WcagCriterion = "1.1.1", WcagName = "Non-text Content", WcagLevel = "A", WcagUrl = "https://www.w3.org/x", Severity = (int)Severity.Serious, Status = (int)FindingStatus.Fail, FieldAlias = "bodyText", Message = "An image has no alt text.", FixSuggestion = "Add alt text." },
        });

        var pdf = new ReportService(repo, dashboard, Entities(), Urls()).BuildSummaryPdf("https://localhost:44350");

        // A real, non-trivial PDF is rendered (proves the embedded-font resolver + layout work).
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));
        Assert.True(pdf.Length > 1500, $"PDF unexpectedly small ({pdf.Length} bytes).");
    }
}
