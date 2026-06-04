using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;

namespace Knowit.Umbraco.A11y.Core.Rules.Html;

/// <summary>
/// Thin wrapper over AngleSharp so content-model rules can inspect the HTML of a field
/// (headings, links, images) without each rule re-implementing parsing. Shared, stateless,
/// thread-safe.
/// </summary>
public static class HtmlFieldParser
{
    private static readonly HtmlParser Parser = new();

    /// <summary>Parse an HTML fragment into a queryable document.</summary>
    public static IHtmlDocument Parse(string? html) => Parser.ParseDocument(html ?? string.Empty);
}
