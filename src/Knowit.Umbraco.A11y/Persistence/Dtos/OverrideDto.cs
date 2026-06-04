using NPoco;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;

namespace Knowit.Umbraco.A11y.Persistence.Dtos;

/// <summary>Compliance evidence for a publish-gate override (FR-07, human-in-the-loop).</summary>
[TableName(TableName)]
[PrimaryKey(nameof(Id), AutoIncrement = true)]
[ExplicitColumns]
public class OverrideDto
{
    public const string TableName = "a11yOverride";

    [Column(nameof(Id))]
    [PrimaryKeyColumn(AutoIncrement = true)]
    public int Id { get; set; }

    [Column(nameof(ContentKey))]
    [Index(IndexTypes.NonClustered)]
    public Guid ContentKey { get; set; }

    [Column(nameof(UserKey))]
    public Guid UserKey { get; set; }

    [Column(nameof(Reason))]
    [Length(2000)]
    public string Reason { get; set; } = string.Empty;

    /// <summary>Highest failing severity at the time of override (snapshot).</summary>
    [Column(nameof(MaxSeverity))]
    public int MaxSeverity { get; set; }

    [Column(nameof(CreatedUtc))]
    public DateTime CreatedUtc { get; set; }
}
