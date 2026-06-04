using PdfSharp.Fonts;

namespace Knowit.Umbraco.A11y.Reporting;

/// <summary>
/// Supplies an embedded DejaVu Sans face to PDFsharp so PDF export works on any OS without relying
/// on system fonts (PDFsharp blocks default fonts on non-Windows). Registered process-wide, once.
/// </summary>
public sealed class A11yFontResolver : IFontResolver
{
    public const string FamilyName = "DejaVu Sans";
    private const string FaceName = "DejaVuSans";

    private static readonly object Gate = new();
    private static bool _registered;

    private static readonly byte[] FontData = LoadEmbeddedFont();

    /// <summary>Set this resolver as the global PDFsharp font resolver (idempotent, thread-safe).</summary>
    public static void EnsureRegistered()
    {
        if (_registered)
        {
            return;
        }

        lock (Gate)
        {
            if (_registered)
            {
                return;
            }

            // FontResolver can only be assigned once per process; ignore if something already set it.
            GlobalFontSettings.FontResolver ??= new A11yFontResolver();
            _registered = true;
        }
    }

    public byte[]? GetFont(string faceName) => FontData;

    public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic)
        // Only the regular face is embedded; bold/italic fall back to it.
        => new FontResolverInfo(FaceName);

    private static byte[] LoadEmbeddedFont()
    {
        var assembly = typeof(A11yFontResolver).Assembly;
        const string resourceName = "Knowit.Umbraco.A11y.Fonts.DejaVuSans.ttf";
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Embedded font '{resourceName}' not found.");
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }
}
