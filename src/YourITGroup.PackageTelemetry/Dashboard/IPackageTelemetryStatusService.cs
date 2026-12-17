namespace YourITGroup.PackageTelemetry.Dashboard;

/// <summary>Works out what the dashboard shows: the same report the daily job would send now.</summary>
public interface IPackageTelemetryStatusService
{
    Task<PackageTelemetryStatus> GetStatusAsync(CancellationToken cancellationToken);
}
