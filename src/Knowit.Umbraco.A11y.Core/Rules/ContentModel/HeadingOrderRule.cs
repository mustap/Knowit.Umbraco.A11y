using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Core.Wcag;

namespace Knowit.Umbraco.A11y.Core.Rules.ContentModel;

/// <summary>
/// Flags heading levels that skip a level going deeper (e.g. an h2 followed by an h4). Skipping
/// levels breaks the document outline. The first heading in a field sets the baseline, so this
/// does not assume editorial content starts at h1 (the template usually owns the h1). Empty
/// headings are ignored here — they are handled by <see cref="EmptyHeadingRule"/>. Maps to
/// WCAG 1.3.1 Info and Relationships.
/// </summary>
public sealed class HeadingOrderRule : IContentRule
{
    public RuleDescriptor Descriptor { get; } = new(
        RuleId: "a11y.heading.skipped-level",
        Title: "Heading level is skipped",
        Criterion: WcagCriteria.InfoAndRelationships,
        DefaultSeverity: Severity.Moderate);

    public IEnumerable<Finding> Evaluate(RuleContext context)
    {
        foreach (var field in context.Page.HtmlFields)
        {
            var document = context.GetDocument(field);

            int? previousLevel = null;

            foreach (var heading in document.QuerySelectorAll("h1, h2, h3, h4, h5, h6"))
            {
                if (string.IsNullOrWhiteSpace(heading.TextContent))
                {
                    continue;
                }

                var level = heading.TagName[1] - '0'; // "H2" -> 2

                if (previousLevel is int prev && level - prev > 1)
                {
                    yield return new Finding
                    {
                        RuleId = Descriptor.RuleId,
                        Criterion = Descriptor.Criterion,
                        Severity = Descriptor.DefaultSeverity,
                        Status = FindingStatus.Fail,
                        FieldAlias = field.Alias,
                        Element = heading.OuterHtml,
                        Message = $"In \"{field.Name}\" a heading jumps from level {prev} to level {level}, "
                            + "skipping a level.",
                        FixSuggestion = $"Use a level {prev + 1} heading instead, so heading levels increase "
                            + "one step at a time.",
                        DeepLinkPath = field.Alias,
                    };
                }

                previousLevel = level;
            }
        }
    }
}
