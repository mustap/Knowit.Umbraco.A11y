using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Core.Wcag;
using Knowit.Umbraco.A11y.Models;
using Xunit;

namespace Knowit.Umbraco.A11y.Tests;

public class DomScanRequestTests
{
    private static DomFindingInput Finding(string severity, string level = "AA") => new(
        RuleId: "axe.color-contrast",
        WcagCriterion: "1.4.3",
        WcagName: "Contrast (Minimum)",
        WcagLevel: level,
        WcagUrl: "https://dequeuniversity.com/rules/axe/4.12/color-contrast",
        Severity: severity,
        Message: "Elements must have sufficient colour contrast",
        Element: "<span>x</span>",
        FixSuggestion: "Increase contrast");

    [Fact]
    public void Maps_findings_to_dom_scan_result_with_score()
    {
        var key = Guid.NewGuid();
        var request = new DomScanRequest(key, "da-DK", [Finding("Critical"), Finding("Moderate")]);

        var result = request.ToScanResult();

        Assert.Equal(key, result.ContentKey);
        Assert.Equal("da-DK", result.Culture);
        Assert.Equal(ScanType.Dom, result.ScanType);
        Assert.Equal(2, result.Findings.Count);
        Assert.Equal(67, result.Score); // 100 - 25 (Critical) - 8 (Moderate)
        Assert.All(result.Findings, f => Assert.Equal(FindingStatus.Fail, f.Status));
        Assert.Equal(Severity.Critical, result.Findings[0].Severity);
        Assert.Equal(WcagLevel.AA, result.Findings[0].Criterion.Level);
    }

    [Fact]
    public void Unknown_severity_and_level_fall_back_to_safe_defaults()
    {
        var request = new DomScanRequest(Guid.NewGuid(), null, [Finding("weird", level: "??")]);

        var finding = Assert.Single(request.ToScanResult().Findings);

        Assert.Equal(Severity.Moderate, finding.Severity);
        Assert.Equal(WcagLevel.AA, finding.Criterion.Level);
    }
}
