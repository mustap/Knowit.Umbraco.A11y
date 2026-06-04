using System.Text.RegularExpressions;
using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Core.Wcag;

namespace Knowit.Umbraco.A11y.Core.Rules.ContentModel;

/// <summary>
/// Flags images that have alt text, but text that is unlikely to be meaningful — a filename
/// (e.g. "DSC_0042.jpg") or a generic placeholder word ("image", "billede"). Complements
/// <see cref="MissingAltTextRule"/> (which handles missing/empty alt). Maps to WCAG 1.1.1.
/// </summary>
public sealed partial class PoorAltTextRule : IContentRule
{
    private static readonly HashSet<string> GenericWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "image", "photo", "picture", "img", "graphic", "icon",
        "billede", "foto", "grafik", "ikon",
    };

    [GeneratedRegex(@"\.(jpe?g|png|gif|webp|svg|bmp|tiff?)$", RegexOptions.IgnoreCase)]
    private static partial Regex FilenameAlt();

    public RuleDescriptor Descriptor { get; } = new(
        RuleId: "a11y.image.poor-alt",
        Title: "Image alt text is not descriptive",
        Criterion: WcagCriteria.NonTextContent,
        DefaultSeverity: Severity.Minor);

    public IEnumerable<Finding> Evaluate(RuleContext context)
    {
        foreach (var field in context.Page.HtmlFields)
        {
            var document = context.GetDocument(field);

            foreach (var img in document.QuerySelectorAll("img[alt]"))
            {
                var alt = img.GetAttribute("alt")?.Trim() ?? string.Empty;
                if (alt.Length == 0)
                {
                    continue; // empty/decorative handled by MissingAltTextRule
                }

                var looksLikeFilename = FilenameAlt().IsMatch(alt) || alt.Contains('_') && !alt.Contains(' ');
                var isGeneric = GenericWords.Contains(alt);

                if (!looksLikeFilename && !isGeneric)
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
                    Message = $"The alt text \"{alt}\" in \"{field.Name}\" looks like a filename or "
                        + "placeholder rather than a description.",
                    FixSuggestion = "Replace it with a short description of what the image conveys.",
                    DeepLinkPath = field.Alias,
                };
            }
        }
    }
}
