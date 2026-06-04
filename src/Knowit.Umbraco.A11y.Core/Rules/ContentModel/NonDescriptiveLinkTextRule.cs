using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Core.Wcag;

namespace Knowit.Umbraco.A11y.Core.Rules.ContentModel;

/// <summary>
/// Flags links whose visible text does not describe their destination — empty link text, or
/// generic phrases like "click here" / "read more" (and their Danish equivalents). Maps to
/// WCAG 2.4.4 Link Purpose (In Context).
/// </summary>
public sealed class NonDescriptiveLinkTextRule : IContentRule
{
    // Lower-cased, trimmed phrases that carry no destination information. EN + DA, since the
    // product targets the Nordic market. (Made configurable/localisable in a later phase.)
    private static readonly HashSet<string> NonDescriptivePhrases = new(StringComparer.OrdinalIgnoreCase)
    {
        // English
        "click here", "click", "here", "read more", "more", "learn more", "link", "this link",
        "this", "details", "see more", "go", "go here", "download",
        // Danish
        "klik her", "klik", "her", "læs mere", "mere", "link", "dette link", "denne", "se mere",
        "detaljer", "hent", "gå hertil",
    };

    public RuleDescriptor Descriptor { get; } = new(
        RuleId: "a11y.link.non-descriptive-text",
        Title: "Link text does not describe its destination",
        Criterion: WcagCriteria.LinkPurposeInContext,
        DefaultSeverity: Severity.Moderate);

    public IEnumerable<Finding> Evaluate(RuleContext context)
    {
        foreach (var field in context.Page.HtmlFields)
        {
            var document = context.GetDocument(field);

            foreach (var anchor in document.QuerySelectorAll("a[href]"))
            {
                var text = anchor.TextContent?.Trim() ?? string.Empty;

                // Links whose only content is an image are covered by the alt-text rule.
                var hasImageOnly = text.Length == 0 && anchor.QuerySelector("img") is not null;
                if (hasImageOnly)
                {
                    continue;
                }

                var isEmpty = text.Length == 0;
                var isGeneric = NonDescriptivePhrases.Contains(text);

                if (!isEmpty && !isGeneric)
                {
                    continue;
                }

                yield return new Finding
                {
                    RuleId = Descriptor.RuleId,
                    Criterion = Descriptor.Criterion,
                    Severity = Descriptor.DefaultSeverity,
                    Status = FindingStatus.Fail,
                    FieldAlias = field.Alias,
                    Element = anchor.OuterHtml,
                    Message = isEmpty
                        ? $"A link in \"{field.Name}\" has no visible text, so its purpose is unclear."
                        : $"The link text \"{text}\" in \"{field.Name}\" does not describe where the link goes.",
                    FixSuggestion = "Rewrite the link text to describe its destination, e.g. "
                        + "\"Download the 2026 annual report\" instead of \"click here\".",
                    DeepLinkPath = field.Alias,
                };
            }
        }
    }
}
