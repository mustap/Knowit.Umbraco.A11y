namespace Knowit.Umbraco.A11y.Core.Models;

/// <summary>Which rule layer produced a result (ARCHITECTURE.md §4.1).</summary>
public enum ScanType
{
    /// <summary>Content-model rules run server-side without rendering (FR-02).</summary>
    ContentModel = 0,

    /// <summary>DOM rules run via axe-core against a rendered preview (FR-03).</summary>
    Dom = 1,
}
