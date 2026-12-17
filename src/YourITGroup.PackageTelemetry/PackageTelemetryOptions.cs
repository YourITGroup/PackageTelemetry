namespace YourITGroup.PackageTelemetry;

/// <summary>The <c>PackageTelemetry</c> section of appsettings.</summary>
public sealed class PackageTelemetryOptions
{
    public const string SectionName = "PackageTelemetry";

    /// <summary>A placeholder until the receiver is live: <c>.invalid</c> never resolves, so nothing arrives anywhere.</summary>
    public const string DefaultEndpoint = "https://package-telemetry.invalid/package-telemetry/v1/report";

    /// <summary><c>true</c> switches package telemetry off for every package.</summary>
    public bool Disabled { get; set; }

    /// <summary><c>true</c> allows sending from a site in the <c>Development</c> environment.</summary>
    public bool SendInDevelopment { get; set; }

    /// <summary>Where reports go. Must be <c>https</c>, or <c>http</c> to the local machine for testing.</summary>
    public string Endpoint { get; set; } = DefaultEndpoint;

    /// <summary>For testing: replaces the random 5 to 60 minute wait before the first send.</summary>
    public TimeSpan? FirstRunDelay { get; set; }

    /// <summary>Per-package settings, by package id (case ignored).</summary>
    public Dictionary<string, PackageTelemetryPackageOptions> Packages { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether <c>PackageTelemetry:Packages:&lt;id&gt;:Disabled</c> switches this package off.</summary>
    public bool IsPackageDisabled(string packageId) =>
        Packages.Any(p => string.Equals(p.Key, packageId, StringComparison.OrdinalIgnoreCase) && p.Value?.Disabled == true);
}

/// <summary>One package's settings, under <c>PackageTelemetry:Packages:&lt;id&gt;</c>.</summary>
public sealed class PackageTelemetryPackageOptions
{
    /// <summary><c>true</c> leaves this package out of the report.</summary>
    public bool Disabled { get; set; }
}
