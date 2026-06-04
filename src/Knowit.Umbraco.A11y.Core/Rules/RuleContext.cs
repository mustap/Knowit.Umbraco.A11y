using AngleSharp.Html.Dom;
using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Core.Rules.Html;

namespace Knowit.Umbraco.A11y.Core.Rules;

/// <summary>
/// Input handed to a rule when it evaluates a page. Parsed HTML documents are memoised per field
/// so each field is parsed once per scan (not once per rule) — keeping scans well under the
/// NFR-01 budget even with many rules. Kept as a small wrapper so it can also carry per-rule
/// configuration in future without changing every rule signature.
/// </summary>
public sealed class RuleContext
{
    private readonly Dictionary<HtmlField, IHtmlDocument> _parsed = new();

    public RuleContext(PageModel page)
    {
        Page = page;
    }

    public PageModel Page { get; }

    /// <summary>The field's HTML parsed into a queryable document, parsed once and cached.</summary>
    public IHtmlDocument GetDocument(HtmlField field)
    {
        if (!_parsed.TryGetValue(field, out var document))
        {
            document = HtmlFieldParser.Parse(field.Html);
            _parsed[field] = document;
        }

        return document;
    }
}
