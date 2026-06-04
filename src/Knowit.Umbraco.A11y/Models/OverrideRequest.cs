namespace Knowit.Umbraco.A11y.Models;

/// <summary>Request body for recording a publish-gate override (FR-07).</summary>
public sealed record OverrideRequest(Guid ContentKey, string Reason);
