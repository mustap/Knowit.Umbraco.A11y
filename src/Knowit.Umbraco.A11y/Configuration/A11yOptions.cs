using Knowit.Umbraco.A11y.Core.Models;

namespace Knowit.Umbraco.A11y.Configuration;

/// <summary>
/// Strongly-typed options bound from the "A11y" appSettings section (FR-11, NFR-05/06).
/// Everything has a safe default so the package behaves sensibly with no configuration:
/// warn-only gate, nothing blocked, no data ever leaving the environment.
/// </summary>
public sealed class A11yOptions
{
    /// <summary>Publish-gate behaviour. Default: warn-only.</summary>
    public PublishGatePolicy PublishGate { get; set; } = PublishGatePolicy.Warn;

    /// <summary>
    /// Minimum severity that blocks a publish when <see cref="PublishGate"/> is
    /// <see cref="PublishGatePolicy.BlockAboveThreshold"/>. Default: Serious.
    /// </summary>
    public Severity BlockThreshold { get; set; } = Severity.Serious;

    /// <summary>
    /// Name of the user group whose members may override a blocked publish (FR-07, NFR-06).
    /// Empty means only administrators may override.
    /// </summary>
    public string OverrideUserGroup { get; set; } = string.Empty;

    /// <summary>
    /// How long after an authorised override is recorded the publish gate keeps honouring it
    /// (the editor records the override, then retries the publish). Default: 5 minutes.
    /// </summary>
    public TimeSpan OverrideWindow { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>How often the background site-wide audit runs (FR-09). Default: daily.</summary>
    public TimeSpan AuditInterval { get; set; } = TimeSpan.FromHours(24);

    /// <summary>Per-rule overrides keyed by rule id (enable/disable, severity) — FR-11.</summary>
    public Dictionary<string, RuleOption> Rules { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Property aliases on media items that hold alternative text. When a media picker references
    /// an item that has one of these properties, its alt text is checked; if a media type has none
    /// of them, alt cannot be judged from the content model (the full-page scan covers it instead).
    /// </summary>
    public IReadOnlyList<string> MediaAltPropertyAliases { get; set; } =
        ["alt", "altText", "alternativeText", "alternateText"];
}

/// <summary>Runtime override for a single rule (FR-11).</summary>
public sealed class RuleOption
{
    public bool Enabled { get; set; } = true;

    /// <summary>When set, replaces the rule's default severity.</summary>
    public Severity? Severity { get; set; }
}
