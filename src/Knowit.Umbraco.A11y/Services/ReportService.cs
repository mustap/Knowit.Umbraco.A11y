using System.Globalization;
using System.Text;
using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Persistence.Dtos;
using Knowit.Umbraco.A11y.Persistence.Repositories;
using Knowit.Umbraco.A11y.Reporting;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;

namespace Knowit.Umbraco.A11y.Services;

/// <inheritdoc />
public sealed class ReportService : IReportService
{
    private static readonly string[] Header =
    [
        "ContentKey", "ContentName", "Url", "Culture", "ScanType", "Score", "ScanUtc",
        "RuleId", "WcagCriterion", "WcagName", "Severity", "Status", "FieldAlias", "Message",
    ];

    // Palette (kept close to the backoffice severity colours).
    private static readonly Color Ink = new(33, 37, 41);
    private static readonly Color Muted = new(108, 117, 125);
    private static readonly Color Line = new(222, 226, 230);
    private static readonly Color HeaderBg = new(33, 37, 41);
    private static readonly Color RowAlt = new(248, 249, 250);
    private static readonly Color Good = new(47, 158, 68);
    private static readonly Color Warn = new(240, 140, 0);
    private static readonly Color Bad = new(214, 57, 57);
    private static readonly Color White = new(255, 255, 255);

    private readonly IScanResultRepository _repository;
    private readonly IDashboardService _dashboard;
    private readonly IEntityService _entityService;
    private readonly IPublishedUrlProvider _urlProvider;

    public ReportService(
        IScanResultRepository repository,
        IDashboardService dashboard,
        IEntityService entityService,
        IPublishedUrlProvider urlProvider)
    {
        _repository = repository;
        _dashboard = dashboard;
        _entityService = entityService;
        _urlProvider = urlProvider;
    }

    private sealed record ReportPage(Guid Key, string Name, string? Culture, int Score, List<FindingDto> Findings);

    public string BuildFindingsCsv()
    {
        var scans = _repository.GetLatestPerContent();
        var byScan = _repository
            .GetFindingsForScans(scans.Select(s => s.Id).ToList())
            .ToLookup(f => f.ScanResultId);

        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", Header));

        foreach (var scan in scans)
        {
            var scanUtc = scan.RunUtc.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
            var scanType = ((ScanType)scan.ScanType).ToString();
            var name = ResolveName(scan.ContentKey);
            var url = ResolveUrl(scan.ContentKey, scan.Culture);

            foreach (var f in byScan[scan.Id])
            {
                sb.AppendLine(string.Join(",", new[]
                {
                    Csv(scan.ContentKey.ToString()),
                    Csv(name),
                    Csv(url),
                    Csv(scan.Culture),
                    Csv(scanType),
                    Csv(scan.Score.ToString(CultureInfo.InvariantCulture)),
                    Csv(scanUtc),
                    Csv(f.RuleId),
                    Csv(f.WcagCriterion),
                    Csv(f.WcagName),
                    Csv(((Severity)f.Severity).ToString()),
                    Csv(((FindingStatus)f.Status).ToString()),
                    Csv(f.FieldAlias),
                    Csv(f.Message),
                }));
            }
        }

        return sb.ToString();
    }

    public byte[] BuildSummaryPdf(string? backofficeBaseUrl = null)
    {
        A11yFontResolver.EnsureRegistered();
        var data = _dashboard.GetDashboard();
        var pages = BuildPages();

        var document = NewDocument();
        var section = document.AddSection();
        section.PageSetup = document.DefaultPageSetup.Clone();
        section.PageSetup.PageFormat = PageFormat.A4;
        section.PageSetup.LeftMargin = Unit.FromCentimeter(2);
        section.PageSetup.RightMargin = Unit.FromCentimeter(2);
        section.PageSetup.TopMargin = Unit.FromCentimeter(1.8);
        section.PageSetup.BottomMargin = Unit.FromCentimeter(1.8);

        AddHeaderBand(section);
        AddSummary(section, data);
        AddPageDetails(section, pages, backofficeBaseUrl);
        AddFooter(section);

        var renderer = new PdfDocumentRenderer { Document = document };
        renderer.RenderDocument();

        using var stream = new MemoryStream();
        renderer.PdfDocument.Save(stream);
        return stream.ToArray();
    }

    // ----- data -----

    private List<ReportPage> BuildPages()
    {
        var latest = _repository.GetLatestPerContent();
        var byScan = _repository
            .GetFindingsForScans(latest.Select(s => s.Id).ToList())
            .ToLookup(f => f.ScanResultId);

        return latest
            .GroupBy(s => s.ContentKey)
            .Select(g =>
            {
                var findings = g.SelectMany(s => byScan[s.Id])
                    .OrderByDescending(f => f.Severity)
                    .ToList();
                var worst = g.OrderBy(s => s.Score).First();
                return new ReportPage(g.Key, ResolveName(g.Key), worst.Culture, worst.Score, findings);
            })
            .OrderBy(p => p.Score)
            .ToList();
    }

    private string ResolveName(Guid contentKey)
    {
        var entity = _entityService.Get(contentKey, UmbracoObjectTypes.Document);
        return string.IsNullOrWhiteSpace(entity?.Name) ? contentKey.ToString() : entity!.Name!;
    }

    /// <summary>Public absolute URL of the content, or empty if it is not routable (e.g. unpublished).</summary>
    private string ResolveUrl(Guid contentKey, string? culture)
    {
        try
        {
            var url = _urlProvider.GetUrl(contentKey, UrlMode.Absolute, string.IsNullOrEmpty(culture) ? null : culture);
            return url is "#" or null ? string.Empty : url;
        }
        catch
        {
            return string.Empty;
        }
    }

    // ----- layout -----

    private static Document NewDocument()
    {
        var document = new Document();
        var normal = document.Styles["Normal"]!;
        normal.Font.Name = A11yFontResolver.FamilyName;
        normal.Font.Size = 9.5;
        normal.Font.Color = Ink;
        return document;
    }

    private static void AddHeaderBand(Section section)
    {
        var band = section.AddParagraph();
        band.Format.Shading.Color = HeaderBg;
        band.Format.LeftIndent = "0.4cm";
        band.Format.SpaceBefore = 0;
        band.Format.SpaceAfter = "0.5cm";
        band.Format.Borders.Distance = "6pt";
        var title = band.AddFormattedText("A11y — Accessibility report", TextFormat.Bold);
        title.Font.Size = 20;
        title.Font.Color = White;
        band.AddLineBreak();
        var sub = band.AddText("WCAG 2.1 AA — editorial accessibility findings");
        band.Format.Font.Color = new Color(206, 212, 218);

        var generated = section.AddParagraph(
            $"Generated {DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)} UTC");
        generated.Format.Font.Color = Muted;
        generated.Format.SpaceAfter = "0.5cm";
        _ = sub;
    }

    private static void AddSummary(Section section, Models.DashboardResponse data)
    {
        var table = section.AddTable();
        table.Borders.Width = 0;
        for (var i = 0; i < 3; i++)
        {
            table.AddColumn(Unit.FromCentimeter(5.6));
        }

        var row = table.AddRow();
        row.Height = "1.6cm";
        row.VerticalAlignment = VerticalAlignment.Center;

        Metric(row.Cells[0], data.AverageScore.ToString(CultureInfo.InvariantCulture), "Average score", ScoreColor(data.AverageScore), White);
        Metric(row.Cells[1], data.PagesScanned.ToString(CultureInfo.InvariantCulture), "Pages scanned", RowAlt, Ink);
        Metric(row.Cells[2], data.TotalFailures.ToString(CultureInfo.InvariantCulture), "Total issues", RowAlt, Ink);

        section.AddParagraph().Format.SpaceAfter = "0.3cm";

        if (data.BySeverity.Count > 0)
        {
            var bySeverity = section.AddParagraph();
            bySeverity.Format.SpaceAfter = "0.5cm";
            bySeverity.AddFormattedText("Issues by severity:  ", TextFormat.Bold);
            bySeverity.AddText(string.Join("    ", data.BySeverity.Select(s => $"{s.Key} {s.Count}")));
        }
    }

    private static void Metric(Cell cell, string value, string label, Color background, Color foreground)
    {
        cell.Shading.Color = background;
        cell.Format.Alignment = ParagraphAlignment.Center;

        var big = cell.AddParagraph(value);
        big.Format.Font.Size = 22;
        big.Format.Font.Bold = true;
        big.Format.Font.Color = foreground;
        big.Format.SpaceBefore = "0.2cm";

        var small = cell.AddParagraph(label);
        small.Format.Font.Size = 8;
        small.Format.Font.Color = foreground;
        small.Format.SpaceAfter = "0.2cm";
    }

    private static void AddPageDetails(Section section, List<ReportPage> pages, string? baseUrl)
    {
        var withFindings = pages.Where(p => p.Findings.Count > 0).ToList();
        if (withFindings.Count == 0)
        {
            section.AddParagraph("No accessibility issues were found on the scanned pages.")
                .Format.Font.Color = Good;
            return;
        }

        foreach (var page in withFindings)
        {
            var heading = section.AddParagraph();
            heading.Format.SpaceBefore = "0.5cm";
            heading.Format.SpaceAfter = "0.15cm";
            heading.Format.Borders.Bottom = new Border { Width = 0.5, Color = Line };

            var nameText = $"{page.Name}  ·  {page.Score}/100"
                + (string.IsNullOrEmpty(page.Culture) ? string.Empty : $"  ·  {page.Culture}");
            if (!string.IsNullOrWhiteSpace(baseUrl))
            {
                var link = heading.AddHyperlink(
                    $"{baseUrl}/umbraco/section/content/workspace/document/edit/{page.Key}", HyperlinkType.Web);
                var ft = link.AddFormattedText(nameText, TextFormat.Bold);
                ft.Font.Size = 13;
                ft.Font.Color = new Color(13, 110, 253);
                ft.Font.Underline = Underline.Single;
            }
            else
            {
                var ft = heading.AddFormattedText(nameText, TextFormat.Bold);
                ft.Font.Size = 13;
            }

            AddFindingsTable(section, page.Findings);
        }
    }

    private static void AddFindingsTable(Section section, List<FindingDto> findings)
    {
        var table = section.AddTable();
        table.Borders.Width = 0.25;
        table.Borders.Color = Line;
        table.LeftPadding = "3pt";
        table.RightPadding = "3pt";
        table.TopPadding = "2pt";
        table.BottomPadding = "2pt";

        table.AddColumn(Unit.FromCentimeter(1.9)); // severity
        table.AddColumn(Unit.FromCentimeter(2.6)); // wcag
        table.AddColumn(Unit.FromCentimeter(6.4)); // issue + fix
        table.AddColumn(Unit.FromCentimeter(2.1)); // field

        var head = table.AddRow();
        head.Shading.Color = HeaderBg;
        head.Format.Font.Bold = true;
        head.Format.Font.Color = White;
        head.Format.Font.Size = 8.5;
        head.Cells[0].AddParagraph("Severity");
        head.Cells[1].AddParagraph("WCAG");
        head.Cells[2].AddParagraph("Issue & how to fix");
        head.Cells[3].AddParagraph("Field");

        var alt = false;
        foreach (var f in findings)
        {
            var row = table.AddRow();
            if (alt)
            {
                row.Shading.Color = RowAlt;
            }

            alt = !alt;

            var manual = f.Status == (int)FindingStatus.NeedsManualReview;
            var severityLabel = manual ? "Needs review" : ((Severity)f.Severity).ToString();
            var sevCell = row.Cells[0].AddParagraph(severityLabel);
            sevCell.Format.Font.Bold = true;
            sevCell.Format.Font.Size = 8.5;
            sevCell.Format.Font.Color = manual ? Muted : SeverityColor(f.Severity);

            var wcagCell = row.Cells[1];
            var wcagText = string.IsNullOrEmpty(f.WcagName)
                ? f.WcagCriterion
                : $"{f.WcagCriterion} {f.WcagName}";
            if (!string.IsNullOrWhiteSpace(f.WcagUrl))
            {
                var p = wcagCell.AddParagraph();
                var link = p.AddHyperlink(f.WcagUrl, HyperlinkType.Web);
                var ft = link.AddText(wcagText + (f.WcagLevel is null ? string.Empty : $" ({f.WcagLevel})"));
                _ = ft;
                p.Format.Font.Size = 8;
                p.Format.Font.Color = new Color(13, 110, 253);
            }
            else
            {
                var p = wcagCell.AddParagraph(wcagText);
                p.Format.Font.Size = 8;
            }

            var issue = row.Cells[2].AddParagraph(f.Message);
            issue.Format.Font.Size = 8.5;
            if (!string.IsNullOrWhiteSpace(f.FixSuggestion))
            {
                var fix = row.Cells[2].AddParagraph();
                fix.AddFormattedText("Fix: ", TextFormat.Bold);
                fix.AddText(f.FixSuggestion);
                fix.Format.Font.Size = 8;
                fix.Format.Font.Color = Muted;
            }

            var field = row.Cells[3].AddParagraph(f.FieldAlias ?? "—");
            field.Format.Font.Size = 8;
            field.Format.Font.Color = Muted;
        }
    }

    private static void AddFooter(Section section)
    {
        var footer = section.Footers.Primary.AddParagraph();
        footer.Format.Font.Size = 7.5;
        footer.Format.Font.Color = Muted;
        footer.Format.Alignment = ParagraphAlignment.Center;
        footer.AddText("A11y — Accessibility for Umbraco · evidence is indicative; criteria marked "
            + "“Needs review” require manual verification.");
    }

    private static Color ScoreColor(int score) => score >= 90 ? Good : score >= 70 ? Warn : Bad;

    private static Color SeverityColor(int severity) => (Severity)severity switch
    {
        Severity.Critical or Severity.Serious => Bad,
        Severity.Moderate => Warn,
        _ => Muted,
    };

    /// <summary>
    /// RFC-4180 CSV field: always quoted, embedded quotes doubled, and guarded against CSV/formula
    /// injection — a value beginning with =, +, -, @ (or a control char) is prefixed with an
    /// apostrophe so spreadsheet apps treat it as text, not a formula.
    /// </summary>
    private static string Csv(string? value)
    {
        var v = value ?? string.Empty;
        if (v.Length > 0 && "=+-@\t\r".IndexOf(v[0]) >= 0)
        {
            v = "'" + v;
        }

        return "\"" + v.Replace("\"", "\"\"") + "\"";
    }
}
