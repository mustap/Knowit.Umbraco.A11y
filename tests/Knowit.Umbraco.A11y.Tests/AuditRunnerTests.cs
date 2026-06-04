using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Core.Wcag;
using Knowit.Umbraco.A11y.Persistence.Dtos;
using Knowit.Umbraco.A11y.Persistence.Repositories;
using Knowit.Umbraco.A11y.Services;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Persistence.Querying;
using Umbraco.Cms.Core.Services;
using Xunit;

namespace Knowit.Umbraco.A11y.Tests;

public class AuditRunnerTests
{
    [Fact]
    public void Scans_published_content_and_records_a_run_summary()
    {
        var published = Substitute.For<IContent>();
        published.Key.Returns(Guid.NewGuid());
        published.Name.Returns("Published page");
        published.Published.Returns(true);
        published.PublishedCultures.Returns(Array.Empty<string>()); // invariant

        var unpublished = Substitute.For<IContent>();
        unpublished.Published.Returns(false);

        var contentService = Substitute.For<IContentService>();
        contentService
            .GetPagedDescendants(Arg.Any<int>(), Arg.Any<long>(), Arg.Any<int>(), out Arg.Any<long>(),
                Arg.Any<IQuery<IContent>?>(), Arg.Any<Ordering?>())
            .Returns(ci =>
            {
                ci[3] = 2L; // total records
                return new[] { published, unpublished };
            });

        // Build the result up front: referencing a substitute getter inside Returns(...) breaks
        // NSubstitute's last-call tracking.
        var scanResult = new ScanResult
        {
            ContentKey = Guid.NewGuid(),
            ScanType = ScanType.ContentModel,
            Findings = [new Finding
            {
                RuleId = "test", Criterion = WcagCriteria.NonTextContent,
                Severity = Severity.Serious, Status = FindingStatus.Fail, Message = "m",
            }],
        }; // score 85

        var scanService = Substitute.For<IPageScanService>();
        scanService.ScanContentItem(published, Arg.Any<string?>()).Returns(scanResult);

        var scanResults = Substitute.For<IScanResultRepository>();
        var auditRuns = Substitute.For<IAuditRunRepository>();

        var runner = new AuditRunner(
            contentService, scanService, scanResults, auditRuns, NullLogger<AuditRunner>.Instance);

        var run = runner.Run();

        // Only the published item is scanned and persisted.
        scanResults.Received(1).Save(Arg.Any<ScanResult>(), "scheduled-audit");
        scanService.DidNotReceive().ScanContentItem(unpublished, Arg.Any<string?>());

        Assert.Equal(1, run.PagesScanned);
        Assert.Equal(1, run.TotalFindings);
        Assert.Equal(85, run.AverageScore);
        auditRuns.Received(1).Save(Arg.Is<AuditRunDto>(d => d.PagesScanned == 1 && d.AverageScore == 85));
    }
}
