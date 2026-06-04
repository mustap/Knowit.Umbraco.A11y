using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Core.Rules;
using Knowit.Umbraco.A11y.Core.Rules.ContentModel;
using Xunit;

namespace Knowit.Umbraco.A11y.Core.Tests;

public class NonDescriptiveLinkTextRuleTests
{
    private static IReadOnlyList<Finding> Run(string html, string? language = "da")
    {
        var page = new PageModel
        {
            ContentKey = Guid.NewGuid(),
            Name = "Test",
            Language = language,
            HtmlFields = [new HtmlField("bodyText", "Body Text", html)],
        };
        return new NonDescriptiveLinkTextRule().Evaluate(new RuleContext(page)).ToList();
    }

    [Theory]
    [InlineData("<a href=\"/x\">click here</a>")]
    [InlineData("<a href=\"/x\">Read more</a>")]
    [InlineData("<a href=\"/x\">klik her</a>")]
    [InlineData("<a href=\"/x\">Læs mere</a>")]
    [InlineData("<a href=\"/x\">  HERE  </a>")]
    public void Generic_link_text_fails(string html)
    {
        var finding = Assert.Single(Run(html));
        Assert.Equal("2.4.4", finding.Criterion.Number);
        Assert.Equal(FindingStatus.Fail, finding.Status);
    }

    [Fact]
    public void Empty_link_text_fails()
    {
        Assert.Single(Run("<a href=\"/x\"></a>"));
    }

    [Fact]
    public void Descriptive_link_text_passes()
    {
        Assert.Empty(Run("<a href=\"/x\">Download the 2026 annual report</a>"));
    }

    [Fact]
    public void Image_only_link_is_left_to_the_alt_rule()
    {
        Assert.Empty(Run("<a href=\"/x\"><img src=\"/i.png\"></a>"));
    }
}

public class EmptyHeadingRuleTests
{
    private static IReadOnlyList<Finding> Run(string html)
    {
        var page = new PageModel
        {
            ContentKey = Guid.NewGuid(),
            Name = "Test",
            HtmlFields = [new HtmlField("bodyText", "Body Text", html)],
        };
        return new EmptyHeadingRule().Evaluate(new RuleContext(page)).ToList();
    }

    [Fact]
    public void Empty_heading_fails()
    {
        Assert.Single(Run("<h2></h2>"));
    }

    [Fact]
    public void Whitespace_only_heading_fails()
    {
        Assert.Single(Run("<h3>   </h3>"));
    }

    [Fact]
    public void Heading_with_text_passes()
    {
        Assert.Empty(Run("<h2>About us</h2>"));
    }
}

public class HeadingOrderRuleTests
{
    private static IReadOnlyList<Finding> Run(string html)
    {
        var page = new PageModel
        {
            ContentKey = Guid.NewGuid(),
            Name = "Test",
            HtmlFields = [new HtmlField("bodyText", "Body Text", html)],
        };
        return new HeadingOrderRule().Evaluate(new RuleContext(page)).ToList();
    }

    [Fact]
    public void Skipped_level_fails()
    {
        var finding = Assert.Single(Run("<h2>A</h2><h4>B</h4>"));
        Assert.Equal("1.3.1", finding.Criterion.Number);
    }

    [Fact]
    public void Sequential_levels_pass()
    {
        Assert.Empty(Run("<h2>A</h2><h3>B</h3><h4>C</h4>"));
    }

    [Fact]
    public void Going_back_up_is_allowed()
    {
        Assert.Empty(Run("<h2>A</h2><h3>B</h3><h2>C</h2>"));
    }

    [Fact]
    public void First_heading_sets_baseline_no_false_positive()
    {
        // Editorial content commonly starts at h2 (template owns the h1).
        Assert.Empty(Run("<h2>Intro</h2>"));
    }

    [Fact]
    public void Empty_heading_does_not_break_the_sequence()
    {
        // The empty h3 is ignored here (EmptyHeadingRule handles it); h2 -> h3 is fine.
        Assert.Empty(Run("<h2>A</h2><h3></h3><h3>B</h3>"));
    }
}

public class LanguageOfPageRuleTests
{
    private static IReadOnlyList<Finding> Run(string? language)
    {
        var page = new PageModel
        {
            ContentKey = Guid.NewGuid(),
            Name = "Test",
            Language = language,
            HtmlFields = [],
        };
        return new LanguageOfPageRule().Evaluate(new RuleContext(page)).ToList();
    }

    [Fact]
    public void Missing_language_needs_manual_review()
    {
        var finding = Assert.Single(Run(null));
        Assert.Equal(FindingStatus.NeedsManualReview, finding.Status);
        Assert.Equal("3.1.1", finding.Criterion.Number);
    }

    [Fact]
    public void Declared_language_passes()
    {
        Assert.Empty(Run("da"));
    }
}
