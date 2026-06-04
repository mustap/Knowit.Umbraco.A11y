using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Core.Wcag;

namespace Knowit.Umbraco.A11y.Core.Rules.ContentModel;

/// <summary>
/// Flags <c>&lt;img&gt;</c> elements in rich-text fields that have a missing or empty
/// <c>alt</c> attribute. Maps to WCAG 1.1.1 Non-text Content.
///
/// This is the first vertical slice of the content-model rule set — it proves the engine,
/// the AngleSharp parsing path and the finding shape end to end. The remaining v1 rules
/// (link text, heading order, empty headings, language) follow the same pattern in P2.
/// </summary>
public sealed class MissingAltTextRule : IContentRule
{
    public RuleDescriptor Descriptor { get; } = new(
        RuleId: "a11y.image.missing-alt",
        Title: "Image is missing alternative text",
        Criterion: WcagCriteria.NonTextContent,
        DefaultSeverity: Severity.Serious);

    public IEnumerable<Finding> Evaluate(RuleContext context)
    {
        foreach (var field in context.Page.HtmlFields)
        {
            var document = context.GetDocument(field);

            foreach (var img in document.QuerySelectorAll("img"))
            {
                // A present-but-empty alt ("") is a valid way to mark decorative images,
                // BUT only when role="presentation"/"none" is also set. Treat a missing alt
                // attribute, or an empty alt without a decorative role, as a failure.
                var alt = img.GetAttribute("alt");
                var role = img.GetAttribute("role");
                var isDecorative = string.Equals(role, "presentation", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(role, "none", StringComparison.OrdinalIgnoreCase);

                var hasMeaningfulAlt = !string.IsNullOrWhiteSpace(alt);

                if (hasMeaningfulAlt || (alt is not null && isDecorative))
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
                    Element = img.OuterHtml,
                    Message = alt is null
                        ? $"An image in \"{field.Name}\" has no alt text. Screen-reader users will not know what it shows."
                        : $"An image in \"{field.Name}\" has an empty alt text but is not marked decorative.",
                    FixSuggestion = "Add concise alt text describing the image's purpose, or mark it decorative "
                        + "(alt=\"\" together with role=\"presentation\") if it carries no information.",
                    DeepLinkPath = field.Alias,
                };
            }
        }
    }
}
