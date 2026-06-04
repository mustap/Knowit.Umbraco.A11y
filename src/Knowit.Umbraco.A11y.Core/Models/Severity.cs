namespace Knowit.Umbraco.A11y.Core.Models;

/// <summary>
/// Finding severity, ordered ascending so the publish-gate threshold (REQUIREMENTS FR-06)
/// can compare with <c>&gt;=</c>. Values are aligned with axe-core impact levels
/// (minor / moderate / serious / critical) plus an informational level.
/// </summary>
public enum Severity
{
    Info = 0,
    Minor = 1,
    Moderate = 2,
    Serious = 3,
    Critical = 4,
}
