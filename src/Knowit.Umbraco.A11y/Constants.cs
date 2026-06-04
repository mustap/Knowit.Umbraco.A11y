namespace Knowit.Umbraco.A11y;

public static class Constants
{
    /// <summary>Swagger document name / API group used to route the management API.</summary>
    public const string ApiName = "knowitumbracoa11y";

    /// <summary>appSettings section the package binds its options from (FR-11).</summary>
    public const string ConfigSection = "A11y";

    /// <summary>Migration plan name (persisted in the key/value store to track state).</summary>
    public const string MigrationPlanName = "Knowit.Umbraco.A11y";
}
