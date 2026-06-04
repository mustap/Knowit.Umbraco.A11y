using NPoco;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;

namespace Knowit.Umbraco.A11y.Persistence.Dtos;

/// <summary>One finding belonging to a <see cref="ScanResultDto"/>.</summary>
[TableName(TableName)]
[PrimaryKey(nameof(Id), AutoIncrement = true)]
[ExplicitColumns]
public class FindingDto
{
    public const string TableName = "a11yFinding";

    [Column(nameof(Id))]
    [PrimaryKeyColumn(AutoIncrement = true)]
    public int Id { get; set; }

    [Column(nameof(ScanResultId))]
    [ForeignKey(typeof(ScanResultDto), Column = nameof(ScanResultDto.Id))]
    [Index(IndexTypes.NonClustered)]
    public int ScanResultId { get; set; }

    [Column(nameof(RuleId))]
    [Length(255)]
    public string RuleId { get; set; } = string.Empty;

    [Column(nameof(WcagCriterion))]
    [Length(20)]
    public string WcagCriterion { get; set; } = string.Empty;

    [Column(nameof(WcagName))]
    [Length(255)]
    [NullSetting(NullSetting = NullSettings.Null)]
    public string? WcagName { get; set; }

    [Column(nameof(WcagLevel))]
    [Length(10)]
    [NullSetting(NullSetting = NullSettings.Null)]
    public string? WcagLevel { get; set; }

    [Column(nameof(WcagUrl))]
    [Length(512)]
    [NullSetting(NullSetting = NullSettings.Null)]
    public string? WcagUrl { get; set; }

    /// <summary>See Core Severity.</summary>
    [Column(nameof(Severity))]
    public int Severity { get; set; }

    /// <summary>See Core FindingStatus.</summary>
    [Column(nameof(Status))]
    public int Status { get; set; }

    [Column(nameof(FieldAlias))]
    [Length(255)]
    [NullSetting(NullSetting = NullSettings.Null)]
    public string? FieldAlias { get; set; }

    [Column(nameof(Message))]
    [Length(2000)]
    public string Message { get; set; } = string.Empty;

    [Column(nameof(FixSuggestion))]
    [Length(2000)]
    [NullSetting(NullSetting = NullSettings.Null)]
    public string? FixSuggestion { get; set; }

    [Column(nameof(DeepLinkPath))]
    [Length(512)]
    [NullSetting(NullSetting = NullSettings.Null)]
    public string? DeepLinkPath { get; set; }
}
