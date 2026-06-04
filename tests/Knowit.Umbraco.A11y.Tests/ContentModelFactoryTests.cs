using Knowit.Umbraco.A11y.Adapters;
using Knowit.Umbraco.A11y.Configuration;
using Microsoft.Extensions.Options;
using NSubstitute;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Xunit;

namespace Knowit.Umbraco.A11y.Tests;

/// <summary>
/// Covers the version-volatile adapter: extracting HTML from RTE values, Block List / Block Grid
/// trees, and synthesising markup from structured link/media pickers.
/// </summary>
public class ContentModelFactoryTests
{
    private static ContentModelFactory Factory(IMediaService? mediaService = null)
    {
        var monitor = Substitute.For<IOptionsMonitor<A11yOptions>>();
        monitor.CurrentValue.Returns(new A11yOptions());
        return new ContentModelFactory(mediaService ?? Substitute.For<IMediaService>(), monitor);
    }

    [Fact]
    public void Extracts_markup_from_new_rte_json()
    {
        var json = """{"markup":"<p>Hello <strong>world</strong></p>","blocks":{"contentData":[]}}""";
        Assert.Equal(["<p>Hello <strong>world</strong></p>"], Factory().ExtractHtmlFragments(json));
    }

    [Fact]
    public void Returns_plain_html_unchanged()
    {
        var html = "<p>Just HTML</p>";
        Assert.Equal([html], Factory().ExtractHtmlFragments(html));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_values_return_nothing(string? raw)
    {
        Assert.Empty(Factory().ExtractHtmlFragments(raw));
    }

    [Fact]
    public void Extracts_rich_text_nested_in_block_list()
    {
        var blockList = """
        {
          "contentData": [
            { "values": [ { "alias": "text", "value": { "markup": "<p>Block <a href=\"/x\">read more</a></p>" } } ] }
          ]
        }
        """;

        Assert.Contains("""<p>Block <a href="/x">read more</a></p>""", Factory().ExtractHtmlFragments(blockList));
    }

    [Fact]
    public void Synthesises_anchor_from_link_picker()
    {
        var blockList = """
        {
          "contentData": [
            { "values": [ { "alias": "cta", "value": [ { "name": "click here", "url": "/page" } ] } ] }
          ]
        }
        """;

        Assert.Contains("""<a href="/page">click here</a>""", Factory().ExtractHtmlFragments(blockList));
    }

    [Fact]
    public void Synthesises_image_with_media_alt_text()
    {
        var mediaKey = Guid.NewGuid();
        var mediaService = MediaWithAlt(mediaKey, altAlias: "alt", altValue: "A red bicycle");

        var value = $$"""{ "contentData": [ { "values": [ { "alias": "img", "value": [ { "mediaKey": "{{mediaKey}}" } ] } ] } ] }""";

        Assert.Contains("""alt="A red bicycle""", Factory(mediaService).ExtractHtmlFragments(value)[0]);
    }

    [Fact]
    public void Media_without_alt_property_is_skipped()
    {
        var mediaKey = Guid.NewGuid();
        var mediaService = MediaWithAlt(mediaKey, altAlias: "caption", altValue: "not an alt field");

        var value = $$"""{ "contentData": [ { "values": [ { "alias": "img", "value": [ { "mediaKey": "{{mediaKey}}" } ] } ] } ] }""";

        // No configured alt property on the media type → can't judge → no fragment.
        Assert.Empty(Factory(mediaService).ExtractHtmlFragments(value));
    }

    private static IMediaService MediaWithAlt(Guid key, string altAlias, string altValue)
    {
        var propertyType = Substitute.For<IPropertyType>();
        propertyType.Alias.Returns(altAlias);
        var property = Substitute.For<IProperty>();
        property.Alias.Returns(altAlias);
        property.PropertyType.Returns(propertyType);
        var properties = new PropertyCollection(new[] { property });

        var media = Substitute.For<IMedia>();
        media.Properties.Returns(properties);
        media.GetValue(altAlias, Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<bool>()).Returns(altValue);

        var mediaService = Substitute.For<IMediaService>();
        mediaService.GetById(key).Returns(media);
        return mediaService;
    }
}
