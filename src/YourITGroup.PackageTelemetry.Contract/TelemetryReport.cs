using System;
using System.Collections.Generic;

namespace YourITGroup.PackageTelemetry.Contract
{
    /// <summary>The daily report one site sends, covering every registered package.</summary>
    /// <param name="SchemaVersion">The contract version, <see cref="ContractLimits.SchemaVersion"/>.</param>
    /// <param name="SiteId">Umbraco's anonymous site identifier.</param>
    /// <param name="UmbracoVersion">Umbraco's version, such as <c>17.9.0</c>.</param>
    /// <param name="DotnetVersion">The .NET runtime version.</param>
    /// <param name="TelemetryLevel">The level the site allows, which decided the features sent.</param>
    /// <param name="Packages">One entry per package.</param>
    public sealed record TelemetryReport(
        int SchemaVersion,
        Guid SiteId,
        string UmbracoVersion,
        string DotnetVersion,
        TelemetryLevel TelemetryLevel,
        IReadOnlyList<PackageReport> Packages);
}
