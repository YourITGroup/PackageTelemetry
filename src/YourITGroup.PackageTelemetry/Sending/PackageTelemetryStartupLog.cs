using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using YourITGroup.PackageTelemetry.Reporting;

namespace YourITGroup.PackageTelemetry.Sending;

/// <summary>One Information line at startup: what will be reported and at which level, or why nothing is.</summary>
internal sealed class PackageTelemetryStartupLog(
    TelemetryConsent consent,
    TelemetryReportBuilder builder,
    IOptionsMonitor<PackageTelemetryOptions> options,
    ILogger<PackageTelemetryStartupLog> logger) : INotificationHandler<UmbracoApplicationStartedNotification>
{
    internal const string DocsUrl = "https://github.com/YourITGroup/PackageTelemetry#readme";

    public void Handle(UmbracoApplicationStartedNotification notification)
    {
        try
        {
            var decision = consent.Decide();
            if (!decision.WillSend)
            {
                logger.LogInformation("Package telemetry is off: {Reason}. See {DocsUrl}", decision.Reason, DocsUrl);
                return;
            }

            var settings = options.CurrentValue;
            var packageIds = builder.DistinctProviders()
                .Select(p => p.PackageId)
                .Where(id => !settings.IsPackageDisabled(id))
                .ToList();

            logger.LogInformation(
                "Package telemetry will report {PackageCount} package(s) ({PackageIds}) daily at level {Level}. See {DocsUrl}",
                packageIds.Count, string.Join(", ", packageIds), decision.Level, DocsUrl);
        }
        catch (Exception ex)
        {
            // Before installation there is no database to read the level from; never fail startup over it.
            logger.LogDebug(ex, "Package telemetry could not work out its state at startup.");
        }
    }
}
