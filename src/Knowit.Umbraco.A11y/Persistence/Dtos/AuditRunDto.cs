using NPoco;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;

namespace Knowit.Umbraco.A11y.Persistence.Dtos;

/// <summary>Summary of a scheduled site-wide audit run, kept for trend reporting (FR-08/FR-09).</summary>
[TableName(TableName)]
[PrimaryKey(nameof(Id), AutoIncrement = true)]
[ExplicitColumns]
public class AuditRunDto
{
    public const string TableName = "a11yAuditRun";

    [Column(nameof(Id))]
    [PrimaryKeyColumn(AutoIncrement = true)]
    public int Id { get; set; }

    [Column(nameof(StartedUtc))]
    public DateTime StartedUtc { get; set; }

    [Column(nameof(FinishedUtc))]
    [NullSetting(NullSetting = NullSettings.Null)]
    public DateTime? FinishedUtc { get; set; }

    [Column(nameof(PagesScanned))]
    public int PagesScanned { get; set; }

    [Column(nameof(TotalFindings))]
    public int TotalFindings { get; set; }

    /// <summary>Average content score across the run (0–100), for the score trend.</summary>
    [Column(nameof(AverageScore))]
    public int AverageScore { get; set; }
}
