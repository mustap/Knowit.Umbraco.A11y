using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Persistence.Dtos;
using Umbraco.Cms.Infrastructure.Scoping;

namespace Knowit.Umbraco.A11y.Persistence.Repositories;

/// <inheritdoc />
public sealed class ScanResultRepository : IScanResultRepository
{
    private readonly IScopeProvider _scopeProvider;

    public ScanResultRepository(IScopeProvider scopeProvider)
    {
        _scopeProvider = scopeProvider;
    }

    public void Save(ScanResult result, string? runBy)
    {
        using var scope = _scopeProvider.CreateScope();

        var scanDto = new ScanResultDto
        {
            ContentKey = result.ContentKey,
            Culture = string.IsNullOrEmpty(result.Culture) ? null : result.Culture,
            ScanType = (int)result.ScanType,
            Score = result.Score,
            RunUtc = DateTime.UtcNow,
            RunBy = runBy,
        };
        scope.Database.Insert(scanDto); // sets scanDto.Id

        foreach (var finding in result.Findings)
        {
            scope.Database.Insert(new FindingDto
            {
                ScanResultId = scanDto.Id,
                RuleId = finding.RuleId,
                WcagCriterion = finding.Criterion.Number,
                WcagName = finding.Criterion.Name,
                WcagLevel = finding.Criterion.Level.ToString(),
                WcagUrl = finding.Criterion.Url,
                Severity = (int)finding.Severity,
                Status = (int)finding.Status,
                FieldAlias = finding.FieldAlias,
                Message = finding.Message,
                FixSuggestion = finding.FixSuggestion,
                DeepLinkPath = finding.DeepLinkPath,
            });
        }

        scope.Complete();
    }

    public IReadOnlyList<ScanResultDto> GetLatestPerContent()
    {
        using var scope = _scopeProvider.CreateScope();

        // One row per content+culture+scan-type: the most recent (highest Id) scan.
        const string sql =
            "SELECT * FROM a11yScanResult WHERE Id IN " +
            "(SELECT MAX(Id) FROM a11yScanResult GROUP BY ContentKey, Culture, ScanType)";

        var rows = scope.Database.Fetch<ScanResultDto>(sql);
        scope.Complete();
        return rows;
    }

    public IReadOnlyList<FindingDto> GetFindingsForScans(IReadOnlyCollection<int> scanResultIds)
    {
        if (scanResultIds.Count == 0)
        {
            return [];
        }

        using var scope = _scopeProvider.CreateScope();
        // NPoco expands an IEnumerable parameter into the IN list.
        var rows = scope.Database.Fetch<FindingDto>(
            "SELECT * FROM a11yFinding WHERE ScanResultId IN (@0)", scanResultIds);
        scope.Complete();
        return rows;
    }
}
