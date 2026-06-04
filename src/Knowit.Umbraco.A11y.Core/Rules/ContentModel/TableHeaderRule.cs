using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Core.Wcag;

namespace Knowit.Umbraco.A11y.Core.Rules.ContentModel;

/// <summary>
/// Flags data tables that have no header cells (<c>&lt;th&gt;</c>). Without headers, screen-reader
/// users cannot associate cells with what they describe. Maps to WCAG 1.3.1 Info and Relationships.
/// </summary>
public sealed class TableHeaderRule : IContentRule
{
    public RuleDescriptor Descriptor { get; } = new(
        RuleId: "a11y.table.no-header",
        Title: "Table has no header cells",
        Criterion: WcagCriteria.InfoAndRelationships,
        DefaultSeverity: Severity.Moderate);

    public IEnumerable<Finding> Evaluate(RuleContext context)
    {
        foreach (var field in context.Page.HtmlFields)
        {
            var document = context.GetDocument(field);

            foreach (var table in document.QuerySelectorAll("table"))
            {
                // Only consider tables that actually contain data cells.
                if (table.QuerySelector("td") is null)
                {
                    continue;
                }

                if (table.QuerySelector("th") is not null)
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
                    Element = table.OuterHtml.Length > 200 ? table.OuterHtml[..200] + "…" : table.OuterHtml,
                    Message = $"A table in \"{field.Name}\" has no header cells, so its data is not "
                        + "associated with column or row headings.",
                    FixSuggestion = "Mark the heading row/column cells as table headers (th), or use the "
                        + "editor's table-header option.",
                    DeepLinkPath = field.Alias,
                };
            }
        }
    }
}
