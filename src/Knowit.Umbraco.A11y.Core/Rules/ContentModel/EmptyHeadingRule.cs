using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Core.Wcag;

namespace Knowit.Umbraco.A11y.Core.Rules.ContentModel;

/// <summary>
/// Flags heading elements (h1–h6) that contain no text. Empty headings break the document
/// outline that assistive technology relies on. Maps to WCAG 1.3.1 Info and Relationships.
/// </summary>
public sealed class EmptyHeadingRule : IContentRule
{
    public RuleDescriptor Descriptor { get; } = new(
        RuleId: "a11y.heading.empty",
        Title: "Heading is empty",
        Criterion: WcagCriteria.InfoAndRelationships,
        DefaultSeverity: Severity.Moderate);

    public IEnumerable<Finding> Evaluate(RuleContext context)
    {
        foreach (var field in context.Page.HtmlFields)
        {
            var document = context.GetDocument(field);

            foreach (var heading in document.QuerySelectorAll("h1, h2, h3, h4, h5, h6"))
            {
                if (!string.IsNullOrWhiteSpace(heading.TextContent))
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
                    Element = heading.OuterHtml,
                    Message = $"An empty {heading.TagName.ToLowerInvariant()} heading in \"{field.Name}\" "
                        + "adds a meaningless entry to the page outline.",
                    FixSuggestion = "Add text to the heading, or remove it if it is not needed.",
                    DeepLinkPath = field.Alias,
                };
            }
        }
    }
}
