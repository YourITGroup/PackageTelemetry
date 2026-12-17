using YourITGroup.PackageTelemetry.Contract;

namespace YourITGroup.PackageTelemetry;

/// <summary>One feature of a package.</summary>
/// <param name="Key">A lower-case dotted name, such as <c>editors.holidays</c>. A key keeps its meaning and its type for good.</param>
/// <param name="Value"><c>true</c>/<c>false</c>, a whole number from 0 to 1,000,000, a string of up to 100 characters, or a list of up to 100 such strings.</param>
/// <param name="Level">From which Umbraco telemetry level the feature may be sent: <see cref="TelemetryLevel.Basic"/> or <see cref="TelemetryLevel.Detailed"/>.</param>
public sealed record TelemetryFeature(string Key, TelemetryValue Value, TelemetryLevel Level);
