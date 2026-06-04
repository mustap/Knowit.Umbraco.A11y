using Knowit.Umbraco.A11y.Core.Models;

namespace Knowit.Umbraco.A11y.Core.Engine;

/// <summary>
/// Runs the registered content-model rules against a page and aggregates the findings into a
/// <see cref="ScanResult"/>. This is the single rules entry point shared by the publish gate,
/// the scheduled audit and the management API (ARCHITECTURE.md §1, Decision D1).
/// </summary>
public interface IAccessibilityEngine
{
    ScanResult Scan(PageModel page);
}
