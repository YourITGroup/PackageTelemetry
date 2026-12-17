namespace YourITGroup.PackageTelemetry.Contract
{
    /// <summary>
    /// How much a site allows to be sent. It mirrors Umbraco's telemetry levels by name, but is the
    /// contract's own, so it never changes with Umbraco. Serialised as its name.
    /// </summary>
    public enum TelemetryLevel
    {
        /// <summary>Nothing is sent, not even the envelope.</summary>
        Minimal,

        /// <summary>The envelope and the features marked <see cref="Basic"/>.</summary>
        Basic,

        /// <summary>The envelope and every feature.</summary>
        Detailed,
    }
}
