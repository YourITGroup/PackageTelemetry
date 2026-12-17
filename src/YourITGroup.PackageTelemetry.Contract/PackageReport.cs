using System.Collections.Generic;

namespace YourITGroup.PackageTelemetry.Contract
{
    /// <summary>One package's part of a report: its id, its version and its features.</summary>
    public sealed record PackageReport(string Id, string Version, IReadOnlyDictionary<string, TelemetryValue> Features);
}
