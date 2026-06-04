using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Core.Rules;
using Knowit.Umbraco.A11y.Core.Rules.ContentModel;
using Xunit;

namespace Knowit.Umbraco.A11y.Core.Tests;

public class TableHeaderRuleTests
{
    private static IReadOnlyList<Finding> Run(string html)
    {
        var page = new PageModel
        {
            ContentKey = Guid.NewGuid(),
            Name = "Test",
            HtmlFields = [new HtmlField("bodyText", "Body Text", html)],
        };
        return new TableHeaderRule().Evaluate(new RuleContext(page)).ToList();
    }

    [Fact]
    public void Table_without_header_cells_fails()
    {
        var finding = Assert.Single(Run("<table><tr><td>a</td><td>b</td></tr></table>"));
        Assert.Equal("1.3.1", finding.Criterion.Number);
    }

    [Fact]
    public void Table_with_th_passes()
    {
        Assert.Empty(Run("<table><tr><th>Name</th></tr><tr><td>a</td></tr></table>"));
    }

    [Fact]
    public void Table_without_data_cells_is_ignored()
    {
        Assert.Empty(Run("<table><tr><th>Only headers</th></tr></table>"));
    }
}

public class PoorAltTextRuleTests
{
    private static IReadOnlyList<Finding> Run(string html)
    {
        var page = new PageModel
        {
            ContentKey = Guid.NewGuid(),
            Name = "Test",
            HtmlFields = [new HtmlField("bodyText", "Body Text", html)],
        };
        return new PoorAltTextRule().Evaluate(new RuleContext(page)).ToList();
    }

    [Theory]
    [InlineData("<img src=\"/x\" alt=\"DSC_0042.jpg\">")]
    [InlineData("<img src=\"/x\" alt=\"image\">")]
    [InlineData("<img src=\"/x\" alt=\"billede\">")]
    [InlineData("<img src=\"/x\" alt=\"my_photo_file\">")]
    public void Poor_alt_fails(string html)
    {
        var finding = Assert.Single(Run(html));
        Assert.Equal("a11y.image.poor-alt", finding.RuleId);
        Assert.Equal(Severity.Minor, finding.Severity);
    }

    [Fact]
    public void Descriptive_alt_passes()
    {
        Assert.Empty(Run("<img src=\"/x\" alt=\"A red bicycle leaning on a brick wall\">"));
    }

    [Fact]
    public void Empty_alt_is_left_to_the_missing_alt_rule()
    {
        Assert.Empty(Run("<img src=\"/x\" alt=\"\">"));
    }
}
