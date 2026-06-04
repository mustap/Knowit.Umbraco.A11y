using Knowit.Umbraco.A11y.Core.Engine;
using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Core.Rules;
using Knowit.Umbraco.A11y.Core.Rules.ContentModel;
using Xunit;

namespace Knowit.Umbraco.A11y.Core.Tests;

public class MissingAltTextRuleTests
{
    private static PageModel PageWithBody(string html) => new()
    {
        ContentKey = Guid.NewGuid(),
        Culture = "da-DK",
        Name = "Test page",
        HtmlFields = [new HtmlField("bodyText", "Body Text", html)],
    };

    private static IReadOnlyList<Finding> Run(string html)
    {
        var rule = new MissingAltTextRule();
        return rule.Evaluate(new RuleContext(PageWithBody(html))).ToList();
    }

    [Fact]
    public void Image_without_alt_attribute_fails()
    {
        var findings = Run("<p>Hello</p><img src=\"/x.jpg\">");

        var finding = Assert.Single(findings);
        Assert.Equal("a11y.image.missing-alt", finding.RuleId);
        Assert.Equal("1.1.1", finding.Criterion.Number);
        Assert.Equal(FindingStatus.Fail, finding.Status);
        Assert.Equal(Severity.Serious, finding.Severity);
        Assert.Equal("bodyText", finding.FieldAlias);
    }

    [Fact]
    public void Image_with_meaningful_alt_passes()
    {
        var findings = Run("<img src=\"/x.jpg\" alt=\"A red bicycle leaning on a wall\">");
        Assert.Empty(findings);
    }

    [Fact]
    public void Empty_alt_without_decorative_role_fails()
    {
        var findings = Run("<img src=\"/x.jpg\" alt=\"\">");
        Assert.Single(findings);
    }

    [Fact]
    public void Decorative_image_with_empty_alt_passes()
    {
        var findings = Run("<img src=\"/x.jpg\" alt=\"\" role=\"presentation\">");
        Assert.Empty(findings);
    }

    [Fact]
    public void Multiple_images_yield_multiple_findings()
    {
        var findings = Run("<img src=\"/a.jpg\"><img src=\"/b.jpg\"><img src=\"/c.jpg\" alt=\"ok\">");
        Assert.Equal(2, findings.Count);
    }
}

public class AccessibilityEngineTests
{
    [Fact]
    public void Engine_aggregates_findings_and_computes_score()
    {
        var engine = new AccessibilityEngine([new MissingAltTextRule()]);

        var page = new PageModel
        {
            ContentKey = Guid.NewGuid(),
            Culture = "en-US",
            HtmlFields = [new HtmlField("bodyText", "Body", "<img src=\"/x.jpg\">")],
        };

        var result = engine.Scan(page);

        Assert.Equal(ScanType.ContentModel, result.ScanType);
        Assert.Equal(1, result.FailureCount);
        Assert.Equal(Severity.Serious, result.MaxFailingSeverity);
        Assert.Equal(85, result.Score); // 100 - 15 (Serious)
    }

    [Fact]
    public void Clean_page_scores_100()
    {
        var engine = new AccessibilityEngine([new MissingAltTextRule()]);
        var page = new PageModel
        {
            ContentKey = Guid.NewGuid(),
            HtmlFields = [new HtmlField("bodyText", "Body", "<p>All good</p>")],
        };

        var result = engine.Scan(page);

        Assert.Equal(100, result.Score);
        Assert.Empty(result.Findings);
        Assert.Null(result.MaxFailingSeverity);
    }
}
