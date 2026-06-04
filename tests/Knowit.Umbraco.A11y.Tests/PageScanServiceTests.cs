using Knowit.Umbraco.A11y.Adapters;
using Knowit.Umbraco.A11y.Configuration;
using Knowit.Umbraco.A11y.Core.Engine;
using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Core.Rules;
using Knowit.Umbraco.A11y.Core.Rules.ContentModel;
using Knowit.Umbraco.A11y.Services;
using Microsoft.Extensions.Options;
using NSubstitute;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Xunit;

namespace Knowit.Umbraco.A11y.Tests;

/// <summary>
/// End-to-end server pipeline: a mocked <see cref="IContentService"/> feeds a real
/// <see cref="ContentModelFactory"/> + <see cref="AccessibilityEngine"/> with the full rule set.
/// Proves that a real RTE value (new JSON shape) flows through adaptation and the rules into the
/// findings the API returns — the link the live HTTP probe could not exercise without auth.
/// </summary>
public class PageScanServiceTests
{
    private static IPageScanService BuildService(IContentService contentService)
    {
        var rules = new IContentRule[]
        {
            new MissingAltTextRule(),
            new NonDescriptiveLinkTextRule(),
            new EmptyHeadingRule(),
            new HeadingOrderRule(),
            new LanguageOfPageRule(),
        };
        var optionsMonitor = Substitute.For<IOptionsMonitor<A11yOptions>>();
        optionsMonitor.CurrentValue.Returns(new A11yOptions());
        var modelFactory = new ContentModelFactory(Substitute.For<IMediaService>(), optionsMonitor);
        return new PageScanService(contentService, modelFactory, new AccessibilityEngine(rules));
    }

    private static IContent FakeContentWithBody(Guid key, string rteJsonOrHtml)
    {
        var propertyType = Substitute.For<IPropertyType>();
        propertyType.PropertyEditorAlias.Returns("Umbraco.RichText");
        propertyType.Name.Returns("Body Text");

        var property = Substitute.For<IProperty>();
        property.Alias.Returns("bodyText");
        property.PropertyType.Returns(propertyType);

        // Build the collection up front: its construction reads property.Alias, which must not
        // happen inside a Returns(...) call (it would confuse NSubstitute's last-call tracking).
        var properties = new PropertyCollection(new[] { property });

        var content = Substitute.For<IContent>();
        content.Key.Returns(key);
        content.Name.Returns("Test page");
        content.AvailableCultures.Returns(new[] { "en-US" }); // varies by culture
        content.GetValue("bodyText", Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<bool>())
            .Returns(rteJsonOrHtml);
        content.Properties.Returns(properties);

        return content;
    }

    [Fact]
    public void Returns_null_when_content_missing()
    {
        var contentService = Substitute.For<IContentService>();
        contentService.GetById(Arg.Any<Guid>()).Returns((IContent?)null);

        Assert.Null(BuildService(contentService).ScanContent(Guid.NewGuid(), "en-US"));
    }

    [Fact]
    public void Scans_real_rte_json_and_finds_image_and_link_issues()
    {
        var key = Guid.NewGuid();
        // The new (Tiptap) RTE stores its value as JSON with a "markup" property.
        var markup = "<h2>Intro</h2><img src=\"/a.jpg\"><a href=\"/x\">click here</a>";
        var rteValue = System.Text.Json.JsonSerializer.Serialize(new
        {
            markup,
            blocks = new { contentData = Array.Empty<object>() },
        });

        var content = FakeContentWithBody(key, rteValue);
        var contentService = Substitute.For<IContentService>();
        contentService.GetById(key).Returns(content);

        var result = BuildService(contentService).ScanContent(key, "en-US");

        Assert.NotNull(result);
        Assert.Equal(key, result!.ContentKey);
        Assert.Equal(ScanType.ContentModel, result.ScanType);

        var ruleIds = result.Findings.Select(f => f.RuleId).ToList();
        Assert.Contains("a11y.image.missing-alt", ruleIds);
        Assert.Contains("a11y.link.non-descriptive-text", ruleIds);
        // Language was supplied via culture, so 3.1.1 should NOT raise a manual-review item.
        Assert.DoesNotContain("a11y.page.language", ruleIds);
        // Findings carry the field alias for deep-linking (FR-05).
        Assert.All(result.Findings, f => Assert.Equal("bodyText", f.FieldAlias));
    }

    [Fact]
    public void Invariant_content_without_culture_flags_language_for_manual_review()
    {
        var key = Guid.NewGuid();
        var content = FakeContentWithBody(key, "<p>Clean content</p>");
        var contentService = Substitute.For<IContentService>();
        contentService.GetById(key).Returns(content);

        var result = BuildService(contentService).ScanContent(key, culture: null);

        Assert.NotNull(result);
        var language = Assert.Single(result!.Findings, f => f.RuleId == "a11y.page.language");
        Assert.Equal(FindingStatus.NeedsManualReview, language.Status);
    }
}
