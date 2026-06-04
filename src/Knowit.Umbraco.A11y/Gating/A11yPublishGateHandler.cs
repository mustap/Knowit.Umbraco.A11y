using Knowit.Umbraco.A11y.Configuration;
using Knowit.Umbraco.A11y.Core.Models;
using Knowit.Umbraco.A11y.Persistence.Repositories;
using Knowit.Umbraco.A11y.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Security;

namespace Knowit.Umbraco.A11y.Gating;

/// <summary>
/// The publish gate (FR-06). On a (cancellable) <see cref="ContentPublishingNotification"/> it
/// scans each entity/culture being published, persists the result, and — when the policy is
/// <see cref="PublishGatePolicy.BlockAboveThreshold"/> — cancels the publish if any finding meets
/// the configured severity threshold, unless an authorised user recorded a recent override
/// (FR-07, human-in-the-loop). Defaults to warn-only so it never blocks out of the box.
/// </summary>
public sealed class A11yPublishGateHandler : INotificationHandler<ContentPublishingNotification>
{
    private readonly IOptions<A11yOptions> _options;
    private readonly IPageScanService _scanService;
    private readonly IScanResultRepository _scanResults;
    private readonly IOverrideRepository _overrides;
    private readonly IBackOfficeSecurityAccessor _security;
    private readonly ILogger<A11yPublishGateHandler> _logger;

    public A11yPublishGateHandler(
        IOptions<A11yOptions> options,
        IPageScanService scanService,
        IScanResultRepository scanResults,
        IOverrideRepository overrides,
        IBackOfficeSecurityAccessor security,
        ILogger<A11yPublishGateHandler> logger)
    {
        _options = options;
        _scanService = scanService;
        _scanResults = scanResults;
        _overrides = overrides;
        _security = security;
        _logger = logger;
    }

    public void Handle(ContentPublishingNotification notification)
    {
        var options = _options.Value;
        if (options.PublishGate == PublishGatePolicy.Off)
        {
            return;
        }

        var user = _security.BackOfficeSecurity?.CurrentUser;
        var runBy = user?.Username ?? "publish-gate";
        var overrideSince = DateTime.UtcNow - options.OverrideWindow;
        var blockers = new List<string>();

        foreach (var content in notification.PublishedEntities)
        {
            var cultures = content.AvailableCultures.Cast<string?>().ToList();
            if (cultures.Count == 0)
            {
                cultures.Add(null); // invariant content
            }

            foreach (var culture in cultures)
            {
                var result = _scanService.ScanContentItem(content, culture);
                _scanResults.Save(result, runBy);

                if (options.PublishGate != PublishGatePolicy.BlockAboveThreshold)
                {
                    continue;
                }

                if (result.MaxFailingSeverity is not Severity severity || severity < options.BlockThreshold)
                {
                    continue;
                }

                if (user is not null && _overrides.HasRecentOverride(content.Key, user.Key, overrideSince))
                {
                    _logger.LogInformation(
                        "[A11y] Publish of {ContentName} ({Culture}) allowed under override by {User}.",
                        content.Name, culture ?? "invariant", runBy);
                    continue;
                }

                blockers.Add($"\"{content.Name}\" ({culture ?? "invariant"}): "
                    + $"{result.FailureCount} issue(s), highest severity {severity}");
            }
        }

        if (blockers.Count == 0)
        {
            return;
        }

        var message = "Publishing was blocked by accessibility checks. Fix the issues, or an "
            + "authorised user can override with a justification. — " + string.Join("; ", blockers);

        _logger.LogInformation("[A11y] Publish blocked: {Message}", message);
        notification.CancelOperation(new EventMessage("Accessibility", message, EventMessageType.Error));
    }
}
