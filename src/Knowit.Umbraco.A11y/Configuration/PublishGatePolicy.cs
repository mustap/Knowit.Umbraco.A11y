namespace Knowit.Umbraco.A11y.Configuration;

/// <summary>How the publish gate (FR-06) behaves. Defaults to <see cref="Warn"/> so the tool is
/// never perceived as blocking out of the box (risk register: "editors perceive the tool as
/// nagging / blocking").</summary>
public enum PublishGatePolicy
{
    /// <summary>Run no gate logic at all.</summary>
    Off = 0,

    /// <summary>Evaluate and record findings, but always allow the publish.</summary>
    Warn = 1,

    /// <summary>Block the publish when a finding meets or exceeds the configured threshold.</summary>
    BlockAboveThreshold = 2,
}
