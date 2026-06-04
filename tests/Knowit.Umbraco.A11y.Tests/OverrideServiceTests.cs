using Knowit.Umbraco.A11y.Configuration;
using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Persistence.Dtos;
using Knowit.Umbraco.A11y.Persistence.Repositories;
using Knowit.Umbraco.A11y.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Services;
using Xunit;

namespace Knowit.Umbraco.A11y.Tests;

public class OverrideServiceTests
{
    private static IUser UserInGroups(params string[] groupAliases)
    {
        var groups = groupAliases.Select(alias =>
        {
            var g = Substitute.For<IReadOnlyUserGroup>();
            g.Alias.Returns(alias);
            return g;
        }).ToArray();

        var user = Substitute.For<IUser>();
        user.Key.Returns(Guid.NewGuid());
        user.Id.Returns(1);
        user.Username.Returns("editor");
        user.Groups.Returns(groups);
        return user;
    }

    private static (OverrideService Service, IOverrideRepository Overrides, IAuditService Audit) Build(
        string overrideGroup = "",
        IContent? content = null)
    {
        var options = Options.Create(new A11yOptions { OverrideUserGroup = overrideGroup });

        var contentService = Substitute.For<IContentService>();
        contentService.GetById(Arg.Any<Guid>()).Returns(content);

        var scan = Substitute.For<IPageScanService>();
        scan.ScanContentItem(Arg.Any<IContent>(), Arg.Any<string?>())
            .Returns(new ScanResult { ContentKey = Guid.NewGuid(), ScanType = ScanType.ContentModel, Findings = [] });

        var overrides = Substitute.For<IOverrideRepository>();
        var audit = Substitute.For<IAuditService>();

        var service = new OverrideService(
            options, contentService, scan, overrides, audit, NullLogger<OverrideService>.Instance);

        return (service, overrides, audit);
    }

    private static IContent FakeContent()
    {
        var content = Substitute.For<IContent>();
        content.Id.Returns(123);
        content.Name.Returns("Page");
        content.AvailableCultures.Returns(Array.Empty<string>());
        return content;
    }

    [Fact]
    public void Admin_is_authorised()
    {
        var (service, _, _) = Build();
        Assert.True(service.IsAuthorised(UserInGroups("admin")));
    }

    [Fact]
    public void Configured_group_is_authorised()
    {
        var (service, _, _) = Build(overrideGroup: "compliance");
        Assert.True(service.IsAuthorised(UserInGroups("compliance")));
    }

    [Fact]
    public void Other_group_is_not_authorised()
    {
        var (service, _, _) = Build(overrideGroup: "compliance");
        Assert.False(service.IsAuthorised(UserInGroups("writer")));
    }

    [Fact]
    public async Task Empty_reason_is_rejected()
    {
        var (service, overrides, _) = Build();
        var outcome = await service.RecordAsync(Guid.NewGuid(), "   ", UserInGroups("admin"));
        Assert.Equal(OverrideOutcome.ReasonRequired, outcome);
        overrides.DidNotReceiveWithAnyArgs().Save(default!);
    }

    [Fact]
    public async Task Unauthorised_user_is_rejected()
    {
        var (service, overrides, _) = Build(overrideGroup: "compliance");
        var outcome = await service.RecordAsync(Guid.NewGuid(), "valid reason", UserInGroups("writer"));
        Assert.Equal(OverrideOutcome.NotAuthorised, outcome);
        overrides.DidNotReceiveWithAnyArgs().Save(default!);
    }

    [Fact]
    public async Task Missing_content_is_reported()
    {
        var (service, _, _) = Build(content: null);
        var outcome = await service.RecordAsync(Guid.NewGuid(), "valid reason", UserInGroups("admin"));
        Assert.Equal(OverrideOutcome.ContentNotFound, outcome);
    }

    [Fact]
    public async Task Authorised_override_is_recorded_and_audited()
    {
        var (service, overrides, audit) = Build(content: FakeContent());
        var key = Guid.NewGuid();

        var outcome = await service.RecordAsync(key, "Legal sign-off obtained", UserInGroups("admin"));

        Assert.Equal(OverrideOutcome.Recorded, outcome);
        overrides.Received(1).Save(Arg.Is<OverrideDto>(d =>
            d.ContentKey == key && d.Reason == "Legal sign-off obtained"));
        await audit.ReceivedWithAnyArgs(1).AddAsync(default, default, default, default!, default!, default!);
    }
}
