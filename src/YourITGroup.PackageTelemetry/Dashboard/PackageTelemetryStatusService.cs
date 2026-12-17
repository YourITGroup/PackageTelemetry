using Microsoft.Extensions.Options;
using YourITGroup.PackageTelemetry.Contract;
using YourITGroup.PackageTelemetry.Reporting;
using YourITGroup.PackageTelemetry.Sending;

namespace YourITGroup.PackageTelemetry.Dashboard;

internal sealed class PackageTelemetryStatusService(
    TelemetryConsent consent,
    TelemetryReportBuilder builder,
    LastSendStore lastSend,
    IOptionsMonitor<PackageTelemetryOptions> options) : IPackageTelemetryStatusService
{
    public async Task<PackageTelemetryStatus> GetStatusAsync(CancellationToken cancellationToken)
    {
        var decision = consent.Decide();
        var settings = options.CurrentValue;
        var packages = builder.DistinctProviders()
            .Select(p => new PackageTelemetryPackageStatus(p.PackageId, p.PackageVersion, settings.IsPackageDisabled(p.PackageId)))
            .ToList();

        // The same builder and serializer as the job: only whitespace differs from the body sent.
        var report = decision.WillSend ? await builder.BuildAsync(decision.Level, cancellationToken) : null;
        var last = lastSend.Read();

        return new PackageTelemetryStatus(
            decision.Level.ToString(),
            decision.WillSend,
            decision.Reason?.ToString(),
            packages,
            report is null ? null : TelemetryJson.Serialize(report, indented: true),
            last is null ? null : new PackageTelemetryLastSend(last.AttemptedUtc, last.Succeeded, last.Outcome));
    }
}
