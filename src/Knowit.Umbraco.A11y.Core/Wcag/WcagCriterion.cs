namespace Knowit.Umbraco.A11y.Core.Wcag;

/// <summary>
/// A WCAG 2.1 success criterion that a rule maps to. Each rule carries exactly one,
/// so every finding can state its criterion (REQUIREMENTS FR-04, §7).
/// </summary>
/// <param name="Number">Dotted criterion number, e.g. "1.1.1".</param>
/// <param name="Name">Human name, e.g. "Non-text Content".</param>
/// <param name="Level">Conformance level (A / AA / AAA).</param>
/// <param name="Url">Canonical W3C understanding/quickref URL.</param>
public sealed record WcagCriterion(string Number, string Name, WcagLevel Level, string Url)
{
    public override string ToString() => $"{Number} {Name} (Level {Level})";
}

/// <summary>
/// Well-known criteria referenced by the v1 rule set. This is the single source of
/// truth for criterion metadata; rules reference these rather than re-declaring text.
/// Extend as rules are added (P2 content-model rules, P4 full coverage).
/// </summary>
public static class WcagCriteria
{
    private const string Quickref = "https://www.w3.org/WAI/WCAG21/quickref/#";

    public static readonly WcagCriterion NonTextContent =
        new("1.1.1", "Non-text Content", WcagLevel.A, Quickref + "non-text-content");

    public static readonly WcagCriterion InfoAndRelationships =
        new("1.3.1", "Info and Relationships", WcagLevel.A, Quickref + "info-and-relationships");

    public static readonly WcagCriterion ContrastMinimum =
        new("1.4.3", "Contrast (Minimum)", WcagLevel.AA, Quickref + "contrast-minimum");

    public static readonly WcagCriterion LinkPurposeInContext =
        new("2.4.4", "Link Purpose (In Context)", WcagLevel.A, Quickref + "link-purpose-in-context");

    public static readonly WcagCriterion HeadingsAndLabels =
        new("2.4.6", "Headings and Labels", WcagLevel.AA, Quickref + "headings-and-labels");

    public static readonly WcagCriterion LanguageOfPage =
        new("3.1.1", "Language of Page", WcagLevel.A, Quickref + "language-of-page");
}
