using Knowit.Umbraco.A11y.Core.Models;
using Umbraco.Cms.Core.Models;

namespace Knowit.Umbraco.A11y.Services;

/// <summary>
/// Loads a content item, adapts it to the neutral model and runs the content-model rules.
/// Shared by the workspace-view API (P2), the publish gate (P3) and the scheduled audit (P4).
/// </summary>
public interface IPageScanService
{
    /// <summary>Run the content-model scan for a content item by key, or null if it does not exist.</summary>
    ScanResult? ScanContent(Guid contentKey, string? culture);

    /// <summary>
    /// Scan a content instance directly — used by the publish gate, which must evaluate the
    /// in-flight entity (with its current values) rather than reload a possibly-stale copy.
    /// </summary>
    ScanResult ScanContentItem(IContent content, string? culture);
}
