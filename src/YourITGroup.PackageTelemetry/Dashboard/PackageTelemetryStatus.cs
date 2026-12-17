namespace YourITGroup.PackageTelemetry.Dashboard;

/// <summary>What the Settings › Package telemetry dashboard shows.</summary>
/// <param name="UmbracoLevel">Umbraco's telemetry level: <c>Minimal</c>, <c>Basic</c> or <c>Detailed</c>.</param>
/// <param name="WillSend">Whether reports go out.</param>
/// <param name="BlockReason">Why not, when they don't: <c>DisabledInSettings</c>, <c>MinimalLevel</c>, <c>DevelopmentEnvironment</c> or <c>InvalidEndpoint</c>.</param>
/// <param name="Packages">Every registered package, the disabled ones included.</param>
/// <param name="NextReport">The exact JSON the next report will send (indented), or null when nothing will be sent.</param>
/// <param name="LastSend">The last attempt, or null before the first.</param>
public sealed record PackageTelemetryStatus(
    string UmbracoLevel,
    bool WillSend,
    string? BlockReason,
    IReadOnlyList<PackageTelemetryPackageStatus> Packages,
    string? NextReport,
    PackageTelemetryLastSend? LastSend);

/// <summary>A registered package, and whether appsettings has switched it off.</summary>
public sealed record PackageTelemetryPackageStatus(string Id, string Version, bool Disabled);

/// <summary>The last attempt to send: when, whether it worked, and what came back (such as <c>HTTP 202</c>).</summary>
public sealed record PackageTelemetryLastSend(DateTimeOffset AttemptedUtc, bool Succeeded, string Outcome);
