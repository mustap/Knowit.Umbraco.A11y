using Umbraco.Cms.Core.Models.Membership;

namespace Knowit.Umbraco.A11y.Services;

/// <summary>Outcome of attempting to record a publish-gate override.</summary>
public enum OverrideOutcome
{
    Recorded,
    NotAuthorised,
    ContentNotFound,
    ReasonRequired,
}

/// <summary>
/// Records authorised publish-gate overrides with a justification, writing both the evidence row
/// and an Umbraco audit-log entry (FR-07, human-in-the-loop). Authorisation is restricted to the
/// configured user group (or administrators).
/// </summary>
public interface IOverrideService
{
    /// <summary>True if the user may override blocked publishes (admin or configured group).</summary>
    bool IsAuthorised(IUser user);

    /// <summary>Validate, authorise and record an override for the given content.</summary>
    Task<OverrideOutcome> RecordAsync(Guid contentKey, string reason, IUser user);
}
