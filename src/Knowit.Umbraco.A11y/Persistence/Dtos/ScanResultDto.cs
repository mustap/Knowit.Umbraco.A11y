using NPoco;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;

namespace Knowit.Umbraco.A11y.Persistence.Dtos;

/// <summary>One persisted scan of a content item (content-model or DOM). See ARCHITECTURE.md §4.6.</summary>
[TableName(TableName)]
[PrimaryKey(nameof(Id), AutoIncrement = true)]
[ExplicitColumns]
public class ScanResultDto
{
    public const string TableName = "a11yScanResult";

    [Column(nameof(Id))]
    [PrimaryKeyColumn(AutoIncrement = true)]
    public int Id { get; set; }

    [Column(nameof(ContentKey))]
    [Index(IndexTypes.NonClustered)]
    public Guid ContentKey { get; set; }

    [Column(nameof(Culture))]
    [Length(40)]
    [NullSetting(NullSetting = NullSettings.Null)]
    public string? Culture { get; set; }

    /// <summary>0 = content-model, 1 = DOM (see Core ScanType).</summary>
    [Column(nameof(ScanType))]
    public int ScanType { get; set; }

    [Column(nameof(Score))]
    public int Score { get; set; }

    [Column(nameof(RunUtc))]
    public DateTime RunUtc { get; set; }

    [Column(nameof(RunBy))]
    [Length(255)]
    [NullSetting(NullSetting = NullSettings.Null)]
    public string? RunBy { get; set; }
}
