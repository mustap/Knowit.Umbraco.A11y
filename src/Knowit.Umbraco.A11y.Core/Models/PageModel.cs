namespace Knowit.Umbraco.A11y.Core.Models;

/// <summary>
/// The neutral, Umbraco-free representation of a page that content-model rules consume.
/// The Umbraco-side content adapter (ARCHITECTURE.md §4.2) is responsible for projecting
/// <c>IContent</c> + its property editors into this shape; the Core rules know nothing
/// about Umbraco. Keeping HTML raw here (rather than pre-parsed) lets the rules + parsing
/// live together in Core and stay fully unit-testable.
/// </summary>
public sealed record PageModel
{
    /// <summary>Umbraco content key (GUID) — opaque to Core, used for reporting/joins.</summary>
    public required Guid ContentKey { get; init; }

    /// <summary>Culture this variant represents, e.g. "da-DK". Empty for invariant content.</summary>
    public string Culture { get; init; } = string.Empty;

    /// <summary>Content node name, used in messages.</summary>
    public string? Name { get; init; }

    /// <summary>
    /// Declared page language (e.g. "da", "en"). Null/empty means the language attribute
    /// could not be determined from the content model (relevant to WCAG 3.1.1).
    /// </summary>
    public string? Language { get; init; }

    /// <summary>HTML-bearing fields (rich text, grid/block markup) to inspect.</summary>
    public IReadOnlyList<HtmlField> HtmlFields { get; init; } = [];
}

/// <summary>An HTML-bearing property on a page.</summary>
/// <param name="Alias">Property alias, e.g. "bodyText". Used for deep-linking (FR-05).</param>
/// <param name="Name">Friendly property name for messages.</param>
/// <param name="Html">Raw HTML value of the property.</param>
public sealed record HtmlField(string Alias, string Name, string Html);
