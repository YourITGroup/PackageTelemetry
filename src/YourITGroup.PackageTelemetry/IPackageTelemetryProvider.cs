using YourITGroup.PackageTelemetry.Contract;

namespace YourITGroup.PackageTelemetry;

/// <summary>
/// What a package adds to the daily report: its id, its version and its features. Register it in the
/// package's composer with <c>builder.AddPackageTelemetry&lt;TProvider&gt;()</c>.
/// </summary>
public interface IPackageTelemetryProvider
{
    /// <summary>The package's id, such as <c>OpenOrClosed</c>, as registered on the receiver.</summary>
    string PackageId { get; }

    /// <summary>The package's version, such as <c>17.6.0</c>.</summary>
    string PackageVersion { get; }

    /// <summary>
    /// The package's features for today's report. It must be cheap: no content scans. Read data types,
    /// settings, and state the package already keeps. Features above the site's level are left out,
    /// and invalid ones are dropped and logged.
    /// </summary>
    Task<IReadOnlyList<TelemetryFeature>> GetFeaturesAsync(CancellationToken cancellationToken);
}
