using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Core.Wcag;

namespace Knowit.Umbraco.A11y.Core.Rules.ContentModel;

/// <summary>
/// Checks that the page declares a language (WCAG 3.1.1 Language of Page). Without rendering,
/// the content model can only tell us the variant's culture; whether the rendered page actually
/// emits a matching <c>html lang</c> attribute is a template concern. So when no language can be
/// derived this is surfaced as <see cref="FindingStatus.NeedsManualReview"/> rather than silently
/// passed — never a false "pass" (REQUIREMENTS §4, §7).
/// </summary>
public sealed class LanguageOfPageRule : IContentRule
{
    public RuleDescriptor Descriptor { get; } = new(
        RuleId: "a11y.page.language",
        Title: "Page language is not declared",
        Criterion: WcagCriteria.LanguageOfPage,
        DefaultSeverity: Severity.Serious,
        IsAutomatable: false);

    public IEnumerable<Finding> Evaluate(RuleContext context)
    {
        if (!string.IsNullOrWhiteSpace(context.Page.Language))
        {
            yield break;
        }

        yield return new Finding
        {
            RuleId = Descriptor.RuleId,
            Criterion = Descriptor.Criterion,
            Severity = Descriptor.DefaultSeverity,
            Status = FindingStatus.NeedsManualReview,
            Message = "The page's language could not be determined from the content. Confirm the "
                + "rendered page sets a matching \"lang\" attribute on the <html> element.",
            FixSuggestion = "Ensure the content variant has a culture/language assigned and that the "
                + "template outputs <html lang=\"…\"> for it.",
        };
    }
}
