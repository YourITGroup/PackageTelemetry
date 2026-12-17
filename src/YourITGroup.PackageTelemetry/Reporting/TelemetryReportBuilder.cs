using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration;
using Umbraco.Cms.Core.Telemetry;
using YourITGroup.PackageTelemetry.Contract;

namespace YourITGroup.PackageTelemetry.Reporting;

/// <summary>
/// Builds one report from every registered package, inside the contract's limits. A broken provider
/// or an invalid feature costs only itself: it is logged and left out, and the rest still send.
/// </summary>
internal sealed class TelemetryReportBuilder(
    IEnumerable<IPackageTelemetryProvider> providers,
    IOptionsMonitor<PackageTelemetryOptions> options,
    ISiteIdentifierService siteIdentifier,
    IUmbracoVersion umbracoVersion,
    ILogger<TelemetryReportBuilder> logger)
{
    /// <summary>The report for this level, or null when nothing is to be sent.</summary>
    public async Task<TelemetryReport?> BuildAsync(TelemetryLevel level, CancellationToken cancellationToken)
    {
        if (level == TelemetryLevel.Minimal)
        {
            return null;
        }

        if (!siteIdentifier.TryGetOrCreateSiteIdentifier(out var siteId) || siteId == Guid.Empty)
        {
            return null;
        }

        var settings = options.CurrentValue;
        var packages = new List<PackageReport>();
        foreach (var provider in DistinctProviders())
        {
            // Anything a provider does may throw; it costs only its own package.
            try
            {
                if (settings.IsPackageDisabled(provider.PackageId))
                {
                    continue;
                }

                packages.Add(await BuildPackageAsync(provider, level, cancellationToken));
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Package telemetry skipped package {PackageId} today: its provider threw.", NameOf(provider));
            }
        }

        if (packages.Count == 0)
        {
            return null;
        }

        var report = new TelemetryReport(
            ContractLimits.SchemaVersion,
            siteId,
            UmbracoVersionText(),
            Environment.Version.ToString(),
            level,
            packages);

        return FitToLimit(report);
    }

    /// <summary>
    /// Every provider with an id and a version, once per package id (case ignored): the first
    /// registration wins, and each later one is logged.
    /// </summary>
    public IReadOnlyList<IPackageTelemetryProvider> DistinctProviders()
    {
        var seen = new Dictionary<string, IPackageTelemetryProvider>(StringComparer.OrdinalIgnoreCase);
        var distinct = new List<IPackageTelemetryProvider>();
        foreach (var provider in providers)
        {
            if (provider is UnavailableProvider unavailable)
            {
                logger.LogWarning(unavailable.Error, "Package telemetry skipped the provider {Provider}: it could not be created.", unavailable.ProviderType.FullName);
                continue;
            }

            string? id, version;
            try
            {
                id = provider.PackageId;
                version = provider.PackageVersion;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Package telemetry skipped the provider {Provider}: reading its id or version threw.", provider.GetType().FullName);
                continue;
            }

            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(version))
            {
                logger.LogWarning("Package telemetry skipped the provider {Provider}: it has no package id or no version.", provider.GetType().FullName);
                continue;
            }

            if (seen.TryGetValue(id, out var first))
            {
                logger.LogWarning(
                    "Package telemetry ignored a second provider for package {PackageId} ({Provider}); {FirstProvider} was registered first.",
                    id, provider.GetType().FullName, first.GetType().FullName);
                continue;
            }

            seen.Add(id, provider);
            distinct.Add(provider);
        }

        return distinct;
    }

    private async Task<PackageReport> BuildPackageAsync(IPackageTelemetryProvider provider, TelemetryLevel level, CancellationToken cancellationToken)
    {
        var packageId = provider.PackageId;
        var features = await provider.GetFeaturesAsync(cancellationToken);

        var kept = new Dictionary<string, TelemetryValue>(StringComparer.Ordinal);
        if (features is null)
        {
            logger.LogWarning("Package telemetry got no feature list from package {PackageId}; it reports its version only.", packageId);
            return new PackageReport(packageId, provider.PackageVersion, kept);
        }

        var dropped = 0;
        foreach (var feature in features)
        {
            if (feature is null)
            {
                logger.LogWarning("Package telemetry dropped a null feature from package {PackageId}.", packageId);
                continue;
            }

            if (feature.Level > level)
            {
                continue;
            }

            var reason = ContractValidation.ValidateKey(feature.Key) ?? ContractValidation.ValidateValue(feature.Value);
            if (reason is not null)
            {
                logger.LogWarning("Package telemetry dropped feature {Key} from package {PackageId}: {Reason}.", feature.Key, packageId, reason);
                continue;
            }

            if (kept.ContainsKey(feature.Key))
            {
                logger.LogWarning("Package telemetry dropped a second feature {Key} from package {PackageId}; the first is kept.", feature.Key, packageId);
                continue;
            }

            if (kept.Count == ContractLimits.MaxFeaturesPerPackage)
            {
                dropped++;
                continue;
            }

            kept.Add(feature.Key, feature.Value);
        }

        if (dropped > 0)
        {
            logger.LogWarning(
                "Package telemetry dropped {Count} feature(s) from package {PackageId}: a package may send at most {Max}.",
                dropped, packageId, ContractLimits.MaxFeaturesPerPackage);
        }

        return new PackageReport(packageId, provider.PackageVersion, kept);
    }

    /// <summary>
    /// Empties the features of the package whose features are largest until the body fits. Each
    /// package stays listed, so its version still counts. Null if even the bare envelope is too big.
    /// </summary>
    private TelemetryReport? FitToLimit(TelemetryReport report)
    {
        while (TelemetryJson.ByteCount(report) > ContractLimits.MaxBodyBytes)
        {
            var largest = report.Packages
                .Select((package, index) => (package, index))
                .Where(p => p.package.Features.Count > 0)
                .OrderByDescending(p => TelemetryJson.ByteCount(report with { Packages = [p.package] }))
                .Select(p => (int?)p.index)
                .FirstOrDefault();

            if (largest is null)
            {
                logger.LogWarning("Package telemetry sent nothing: even without features the report is above {Max} bytes.", ContractLimits.MaxBodyBytes);
                return null;
            }

            var package = report.Packages[largest.Value];
            logger.LogWarning(
                "Package telemetry dropped every feature of package {PackageId} today: the report was above {Max} bytes (32 KB).",
                package.Id, ContractLimits.MaxBodyBytes);

            var packages = report.Packages.ToArray();
            packages[largest.Value] = package with { Features = new Dictionary<string, TelemetryValue>() };
            report = report with { Packages = packages };
        }

        return report;
    }

    private static string NameOf(IPackageTelemetryProvider provider)
    {
        try
        {
            return provider.PackageId;
        }
        catch (Exception)
        {
            return provider.GetType().FullName ?? provider.GetType().Name;
        }
    }

    private string UmbracoVersionText()
    {
        var version = umbracoVersion.SemanticVersion;
        var text = $"{version.Major}.{version.Minor}.{version.Patch}";
        return string.IsNullOrEmpty(version.Prerelease) ? text : text + "-" + version.Prerelease;
    }
}
