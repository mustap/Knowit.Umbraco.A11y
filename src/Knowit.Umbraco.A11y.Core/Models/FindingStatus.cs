namespace Knowit.Umbraco.A11y.Core.Models;

/// <summary>
/// Outcome classification for a checked criterion. A criterion that cannot be tested
/// automatically is surfaced as <see cref="NeedsManualReview"/> — never silently passed
/// (REQUIREMENTS §4, §7).
/// </summary>
public enum FindingStatus
{
    /// <summary>Automatically determined to fail.</summary>
    Fail = 0,

    /// <summary>Automatically determined to pass.</summary>
    Pass = 1,

    /// <summary>Cannot be evaluated automatically; a human must check it.</summary>
    NeedsManualReview = 2,
}
