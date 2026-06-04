namespace Knowit.Umbraco.A11y.Core.Models;

/// <summary>
/// The outcome of running a rule layer against a page: the findings plus a derived score.
/// Core stays clock-free and identity-free — the Umbraco side stamps run time / run-by and
/// persists this (ARCHITECTURE.md §4.6).
/// </summary>
public sealed record ScanResult
{
    public required Guid ContentKey { get; init; }

    public string Culture { get; init; } = string.Empty;

    public required ScanType ScanType { get; init; }

    public required IReadOnlyList<Finding> Findings { get; init; }

    /// <summary>
    /// Indicative 0–100 accessibility score for this scan (100 = no automatic failures).
    /// Each failing finding subtracts a severity-weighted amount; "needs manual review"
    /// findings do not reduce the score (they are not failures).
    /// </summary>
    public int Score => ComputeScore(Findings);

    /// <summary>Count of findings that are automatic failures.</summary>
    public int FailureCount => Findings.Count(f => f.Status == FindingStatus.Fail);

    /// <summary>Highest severity among failing findings, or null if none fail.</summary>
    public Severity? MaxFailingSeverity => Findings
        .Where(f => f.Status == FindingStatus.Fail)
        .Select(f => (Severity?)f.Severity)
        .DefaultIfEmpty(null)
        .Max();

    private static int ComputeScore(IReadOnlyList<Finding> findings)
    {
        var penalty = 0;
        foreach (var f in findings)
        {
            if (f.Status != FindingStatus.Fail)
            {
                continue;
            }

            penalty += f.Severity switch
            {
                Severity.Critical => 25,
                Severity.Serious => 15,
                Severity.Moderate => 8,
                Severity.Minor => 3,
                _ => 1,
            };
        }

        return Math.Clamp(100 - penalty, 0, 100);
    }
}
