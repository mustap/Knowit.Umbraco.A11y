using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Knowit.Umbraco.A11y.Configuration;
using Knowit.Umbraco.A11y.Core.Models;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Cms = Umbraco.Cms.Core.Constants;

namespace Knowit.Umbraco.A11y.Adapters;

/// <summary>
/// Default <see cref="IContentModelFactory"/>. Projects an <see cref="IContent"/> into the neutral
/// model the Core rules consume. It extracts:
/// <list type="bullet">
///   <item>Rich Text markup — top level and nested anywhere in Block List / Block Grid content.</item>
///   <item>Link pickers (Multi URL Picker) — synthesised as <c>&lt;a&gt;</c> so the link-text rule
///   applies to the link's name.</item>
///   <item>Media pickers — synthesised as <c>&lt;img&gt;</c> using the referenced media item's alt
///   text, so the alt-text rule applies. Only judged when the media type actually has an alt-type
///   property (see <see cref="A11yOptions.MediaAltPropertyAliases"/>); otherwise left to the DOM scan.</item>
/// </list>
/// This is the only component that understands Umbraco property-editor shapes (the version-volatile
/// code, ARCHITECTURE.md §4.2).
/// </summary>
public sealed partial class ContentModelFactory : IContentModelFactory
{
    private static readonly string[] HtmlBearingEditors =
    [
        Cms.PropertyEditors.Aliases.RichText,
        Cms.PropertyEditors.Aliases.BlockList,
        Cms.PropertyEditors.Aliases.BlockGrid,
        Cms.PropertyEditors.Aliases.MultiUrlPicker,
        Cms.PropertyEditors.Aliases.MediaPicker3,
    ];

    [GeneratedRegex(@"<[a-zA-Z/!]")]
    private static partial Regex LooksLikeHtml();

    private readonly IMediaService _mediaService;
    private readonly IOptionsMonitor<A11yOptions> _options;

    public ContentModelFactory(IMediaService mediaService, IOptionsMonitor<A11yOptions> options)
    {
        _mediaService = mediaService;
        _options = options;
    }

    public PageModel Create(IContent content, string? culture)
    {
        ArgumentNullException.ThrowIfNull(content);

        // Normalise the culture so every scan path agrees: only keep it when the content actually
        // varies by that culture, otherwise treat the item as invariant. Without this, invariant
        // content scanned from the workspace (which passes the app language, e.g. "en-US") and from
        // the gate/audit (which use invariant) produce duplicate rows. (FR-08 dedup.)
        var requested = string.IsNullOrWhiteSpace(culture) ? null : culture;
        var normalisedCulture =
            requested is not null && content.AvailableCultures.Contains(requested, StringComparer.OrdinalIgnoreCase)
                ? requested
                : null;

        var htmlFields = new List<HtmlField>();
        foreach (var property in content.Properties)
        {
            if (Array.IndexOf(HtmlBearingEditors, property.PropertyType.PropertyEditorAlias) < 0)
            {
                continue;
            }

            var raw = content.GetValue(property.Alias, normalisedCulture) ?? content.GetValue(property.Alias);
            foreach (var html in ExtractHtmlFragments(raw))
            {
                htmlFields.Add(new HtmlField(property.Alias, property.PropertyType.Name, html));
            }
        }

        return new PageModel
        {
            ContentKey = content.Key,
            Culture = normalisedCulture ?? string.Empty,
            Name = normalisedCulture is null ? content.Name : content.GetCultureName(normalisedCulture) ?? content.Name,
            Language = normalisedCulture, // presence is what WCAG 3.1.1 cares about; null => manual review
            HtmlFields = htmlFields,
        };
    }

    /// <summary>
    /// All HTML fragments in a property value: Rich Text markup, synthesised link/media markup,
    /// found anywhere in the (possibly nested) JSON value, or the whole value when it is plain HTML.
    /// </summary>
    internal IReadOnlyList<string> ExtractHtmlFragments(object? raw)
    {
        var value = raw as string ?? raw?.ToString();
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        var trimmed = value.TrimStart();
        if (trimmed.StartsWith('{') || trimmed.StartsWith('['))
        {
            try
            {
                using var document = JsonDocument.Parse(value);
                var fragments = new List<string>();
                Collect(document.RootElement, fragments);
                return fragments;
            }
            catch (JsonException)
            {
                // Not JSON after all — fall through and treat as HTML.
            }
        }

        return [value];
    }

    private void Collect(JsonElement element, List<string> sink)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                if (element.TryGetProperty("markup", out var markup) && markup.ValueKind == JsonValueKind.String)
                {
                    var html = markup.GetString();
                    if (!string.IsNullOrWhiteSpace(html))
                    {
                        sink.Add(html);
                    }
                }

                foreach (var property in element.EnumerateObject())
                {
                    if (property.NameEquals("markup"))
                    {
                        continue; // already collected; don't re-add via the HTML-string heuristic
                    }

                    Collect(property.Value, sink);
                }

                break;

            case JsonValueKind.Array:
                if (IsMediaPickerArray(element))
                {
                    foreach (var item in element.EnumerateArray())
                    {
                        AddMediaImage(item, sink);
                    }
                }
                else if (IsLinkPickerArray(element))
                {
                    foreach (var item in element.EnumerateArray())
                    {
                        AddLinkAnchor(item, sink);
                    }
                }
                else
                {
                    foreach (var item in element.EnumerateArray())
                    {
                        Collect(item, sink);
                    }
                }

                break;

            case JsonValueKind.String:
                var s = element.GetString();
                if (string.IsNullOrWhiteSpace(s))
                {
                    break;
                }

                var t = s.TrimStart();
                if (t.StartsWith('{') || t.StartsWith('['))
                {
                    try
                    {
                        using var nested = JsonDocument.Parse(s);
                        Collect(nested.RootElement, sink);
                    }
                    catch (JsonException)
                    {
                        // ignore
                    }
                }
                else if (LooksLikeHtml().IsMatch(s))
                {
                    sink.Add(s);
                }

                break;
        }
    }

    private static bool IsMediaPickerArray(JsonElement array) =>
        array.GetArrayLength() > 0 && AllItemsHave(array, "mediaKey");

    private static bool IsLinkPickerArray(JsonElement array) =>
        array.GetArrayLength() > 0 &&
        array.EnumerateArray().All(i =>
            i.ValueKind == JsonValueKind.Object &&
            i.TryGetProperty("name", out _) &&
            (i.TryGetProperty("url", out _) || i.TryGetProperty("route", out _) || i.TryGetProperty("udi", out _)));

    private static bool AllItemsHave(JsonElement array, string property) =>
        array.EnumerateArray().All(i =>
            i.ValueKind == JsonValueKind.Object && i.TryGetProperty(property, out _));

    /// <summary>Synthesise an anchor from a Multi URL Picker entry so the link-text rule applies.</summary>
    private static void AddLinkAnchor(JsonElement item, List<string> sink)
    {
        var name = item.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String
            ? n.GetString() ?? string.Empty
            : string.Empty;
        var url = item.TryGetProperty("url", out var u) && u.ValueKind == JsonValueKind.String
            ? u.GetString() ?? "#"
            : "#";

        sink.Add($"<a href=\"{Escape(url)}\">{Escape(name)}</a>");
    }

    /// <summary>
    /// Synthesise an image from a Media Picker entry using the media item's alt text, so the alt-text
    /// rule applies. Skipped when the media can't be resolved or has no alt-type property.
    /// </summary>
    private void AddMediaImage(JsonElement item, List<string> sink)
    {
        if (!item.TryGetProperty("mediaKey", out var keyElement) ||
            keyElement.ValueKind != JsonValueKind.String ||
            !Guid.TryParse(keyElement.GetString(), out var mediaKey))
        {
            return;
        }

        var media = _mediaService.GetById(mediaKey);
        if (media is null)
        {
            return;
        }

        var altAliases = _options.CurrentValue.MediaAltPropertyAliases;
        var altProperty = media.Properties.FirstOrDefault(p =>
            altAliases.Contains(p.Alias, StringComparer.OrdinalIgnoreCase));

        if (altProperty is null)
        {
            // The media type has no alt field — alt can't be judged here; the DOM scan covers it.
            return;
        }

        var alt = media.GetValue(altProperty.Alias)?.ToString() ?? string.Empty;
        sink.Add($"<img src=\"#\" alt=\"{Escape(alt)}\" />");
    }

    private static string Escape(string value) => new StringBuilder(value)
        .Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;")
        .ToString();
}
