using Knowit.Umbraco.A11y.Configuration;
using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Persistence.Dtos;
using Knowit.Umbraco.A11y.Persistence.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Services;
using Cms = Umbraco.Cms.Core.Constants;

namespace Knowit.Umbraco.A11y.Services;

/// <inheritdoc />
public sealed class OverrideService : IOverrideService
{
    private readonly IOptions<A11yOptions> _options;
    private readonly IContentService _contentService;
    private readonly IPageScanService _scanService;
    private readonly IOverrideRepository _overrides;
    private readonly IAuditService _auditService;
    private readonly ILogger<OverrideService> _logger;

    public OverrideService(
        IOptions<A11yOptions> options,
        IContentService contentService,
        IPageScanService scanService,
        IOverrideRepository overrides,
        IAuditService auditService,
        ILogger<OverrideService> logger)
    {
        _options = options;
        _contentService = contentService;
        _scanService = scanService;
        _overrides = overrides;
        _auditService = auditService;
        _logger = logger;
    }

    public bool IsAuthorised(IUser user)
    {
        var aliases = user.Groups.Select(g => g.Alias).ToHashSet(StringComparer.Ordinal);
        if (aliases.Contains(Cms.Security.AdminGroupAlias))
        {
            return true;
        }

        var configured = _options.Value.OverrideUserGroup;
        return !string.IsNullOrWhiteSpace(configured) && aliases.Contains(configured);
    }

    public async Task<OverrideOutcome> RecordAsync(Guid contentKey, string reason, IUser user)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return OverrideOutcome.ReasonRequired;
        }

        if (!IsAuthorised(user))
        {
            return OverrideOutcome.NotAuthorised;
        }

        var content = _contentService.GetById(contentKey);
        if (content is null)
        {
            return OverrideOutcome.ContentNotFound;
        }

        _overrides.Save(new OverrideDto
        {
            ContentKey = contentKey,
            UserKey = user.Key,
            Reason = reason,
            MaxSeverity = (int)ComputeMaxSeverity(content),
            CreatedUtc = DateTime.UtcNow,
        });

        // Compliance evidence in the Umbraco audit log, in addition to the a11yOverride row.
        await _auditService.AddAsync(
            AuditType.Custom,
            user.Key,
            content.Id,
            "Document",
            $"[A11y] Publish-gate override recorded. Justification: {reason}",
            string.Empty);

        _logger.LogInformation(
            "[A11y] Override recorded for {ContentName} by {User}.", content.Name, user.Username);

        return OverrideOutcome.Recorded;
    }

    private Severity ComputeMaxSeverity(IContent content)
    {
        var cultures = content.AvailableCultures.Cast<string?>().ToList();
        if (cultures.Count == 0)
        {
            cultures.Add(null);
        }

        Severity? max = null;
        foreach (var culture in cultures)
        {
            if (_scanService.ScanContentItem(content, culture).MaxFailingSeverity is Severity s &&
                (max is null || s > max))
            {
                max = s;
            }
        }

        return max ?? Severity.Info;
    }
}
