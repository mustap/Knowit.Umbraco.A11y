using System.Diagnostics;
using Knowit.Umbraco.A11y.Core.Engine;
using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Core.Rules;
using Knowit.Umbraco.A11y.Core.Rules.ContentModel;
using Xunit;
using Xunit.Abstractions;

namespace Knowit.Umbraco.A11y.Core.Tests;

/// <summary>
/// NFR-01: a content-model scan of a typical page completes well under ~300 ms. Uses a deliberately
/// large page (more fields/markup than typical) to leave headroom; HTML is parsed once per field
/// across all rules (see <see cref="RuleContext.GetDocument"/>).
/// </summary>
public class ScanPerformanceTests
{
    private readonly ITestOutputHelper _output;

    public ScanPerformanceTests(ITestOutputHelper output) => _output = output;

    private static AccessibilityEngine FullEngine() => new(
    [
        new MissingAltTextRule(),
        new PoorAltTextRule(),
        new NonDescriptiveLinkTextRule(),
        new EmptyHeadingRule(),
        new HeadingOrderRule(),
        new TableHeaderRule(),
        new LanguageOfPageRule(),
    ]);

    private static PageModel LargePage()
    {
        // ~20 rich-text fields, each with headings, images, links and a table — larger than typical.
        const string body = """
            <h2>Section heading</h2>
            <p>Some introductory text with a <a href="/x">read more</a> link and another
               <a href="/y">proper descriptive link about annual reports</a>.</p>
            <img src="/a.jpg"><img src="/b.jpg" alt="A described image">
            <h4>Skipped level heading</h4>
            <table><tr><td>data</td><td>more</td></tr></table>
            <p>More body copy to make parsing realistic, repeated a few times for weight.
               More body copy to make parsing realistic, repeated a few times for weight.</p>
            """;

        var fields = Enumerable.Range(0, 20)
            .Select(i => new HtmlField($"body{i}", $"Body {i}", body))
            .ToList();

        return new PageModel
        {
            ContentKey = Guid.NewGuid(),
            Culture = "da-DK",
            Language = "da-DK",
            HtmlFields = fields,
        };
    }

    [Fact]
    public void Large_page_scans_well_under_the_budget()
    {
        var engine = FullEngine();
        var page = LargePage();

        engine.Scan(page); // warm up (JIT, AngleSharp init)

        var sw = Stopwatch.StartNew();
        var result = engine.Scan(page);
        sw.Stop();

        _output.WriteLine($"Scanned {page.HtmlFields.Count} fields in {sw.Elapsed.TotalMilliseconds:F1} ms, "
            + $"{result.Findings.Count} findings.");

        Assert.True(result.Findings.Count > 0); // sanity: it actually did work
        Assert.True(sw.Elapsed.TotalMilliseconds < 300,
            $"Scan took {sw.Elapsed.TotalMilliseconds:F0} ms, exceeding the 300 ms NFR-01 budget.");
    }
}
