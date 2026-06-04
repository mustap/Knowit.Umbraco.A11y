using Knowit.Umbraco.A11y.Configuration;
using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Core.Wcag;
using Knowit.Umbraco.A11y.Gating;
using Knowit.Umbraco.A11y.Persistence.Repositories;
using Knowit.Umbraco.A11y.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Security;
using Xunit;

namespace Knowit.Umbraco.A11y.Tests;

public class PublishGateTests
{
    private static ScanResult ResultWith(Severity? failingSeverity)
    {
        Finding[] findings = failingSeverity is Severity s
            ? [new Finding
                {
                    RuleId = "test",
                    Criterion = WcagCriteria.NonTextContent,
                    Severity = s,
                    Status = FindingStatus.Fail,
                    Message = "m",
                }]
            : [];

        return new ScanResult
        {
            ContentKey = Guid.NewGuid(),
            ScanType = ScanType.ContentModel,
            Findings = findings,
        };
    }

    private sealed record Harness(
        ContentPublishingNotification Notification,
        IScanResultRepository ScanResults,
        IOverrideRepository Overrides);

    private static Harness Run(
        PublishGatePolicy policy,
        Severity? findingSeverity,
        Severity threshold = Severity.Serious,
        bool hasOverride = false)
    {
        var key = Guid.NewGuid();
        var content = Substitute.For<IContent>();
        content.Key.Returns(key);
        content.Name.Returns("Page");
        content.AvailableCultures.Returns(Array.Empty<string>()); // invariant

        var notification = new ContentPublishingNotification(content, new EventMessages());

        var options = Options.Create(new A11yOptions { PublishGate = policy, BlockThreshold = threshold });

        var scan = Substitute.For<IPageScanService>();
        scan.ScanContentItem(content, Arg.Any<string?>()).Returns(ResultWith(findingSeverity));

        var scanResults = Substitute.For<IScanResultRepository>();

        var overrides = Substitute.For<IOverrideRepository>();
        overrides.HasRecentOverride(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<DateTime>()).Returns(hasOverride);

        var user = Substitute.For<IUser>();
        user.Key.Returns(Guid.NewGuid());
        user.Username.Returns("editor");
        var boSecurity = Substitute.For<IBackOfficeSecurity>();
        boSecurity.CurrentUser.Returns(user);
        var security = Substitute.For<IBackOfficeSecurityAccessor>();
        security.BackOfficeSecurity.Returns(boSecurity);

        var handler = new A11yPublishGateHandler(
            options, scan, scanResults, overrides, security,
            NullLogger<A11yPublishGateHandler>.Instance);

        handler.Handle(notification);

        return new Harness(notification, scanResults, overrides);
    }

    [Fact]
    public void Off_does_not_scan_or_cancel()
    {
        var h = Run(PublishGatePolicy.Off, Severity.Critical);
        Assert.False(h.Notification.Cancel);
        h.ScanResults.DidNotReceiveWithAnyArgs().Save(default!, default);
    }

    [Fact]
    public void Warn_records_results_but_never_cancels()
    {
        var h = Run(PublishGatePolicy.Warn, Severity.Critical);
        Assert.False(h.Notification.Cancel);
        h.ScanResults.ReceivedWithAnyArgs(1).Save(default!, default);
    }

    [Fact]
    public void Block_cancels_when_finding_meets_threshold()
    {
        var h = Run(PublishGatePolicy.BlockAboveThreshold, Severity.Serious, threshold: Severity.Serious);
        Assert.True(h.Notification.Cancel);
    }

    [Fact]
    public void Block_allows_when_below_threshold()
    {
        var h = Run(PublishGatePolicy.BlockAboveThreshold, Severity.Minor, threshold: Severity.Serious);
        Assert.False(h.Notification.Cancel);
    }

    [Fact]
    public void Block_allows_when_valid_override_exists()
    {
        var h = Run(PublishGatePolicy.BlockAboveThreshold, Severity.Critical, threshold: Severity.Serious, hasOverride: true);
        Assert.False(h.Notification.Cancel);
    }
}
