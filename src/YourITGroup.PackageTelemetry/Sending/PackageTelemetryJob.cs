using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Infrastructure.BackgroundJobs;
using YourITGroup.PackageTelemetry.Reporting;

namespace YourITGroup.PackageTelemetry.Sending;

/// <summary>
/// Sends the report once a day, when the site's consent allows it, and never disturbs the site.
/// </summary>
/// <remarks>
/// It declares every member of Umbraco 17's and Umbraco 19's <see cref="IRecurringBackgroundJob"/>, so
/// one source compiles against both. The net10.0 build compiles against 17.0.0, which lacks
/// <see cref="IgnoredDelay"/>, <see cref="IgnoredDelayChanged"/> and <see cref="RunJobAsync(CancellationToken)"/>;
/// 17.5 and later add them with defaults. Those three are virtual (so the class is not sealed): only a
/// virtual member takes the place of a default the interface gained after compile time.
/// </remarks>
internal class PackageTelemetryJob : IRecurringBackgroundJob
{
    /// <summary>A second attempt sooner than this after the last one does nothing, whatever the restarts.</summary>
    internal static readonly TimeSpan MinimumInterval = TimeSpan.FromHours(23);

    private readonly TelemetryConsent _consent;
    private readonly LastSendStore _lastSend;
    private readonly TelemetryReportBuilder _builder;
    private readonly TelemetryClient _client;
    private readonly TimeProvider _time;
    private readonly ILogger<PackageTelemetryJob> _logger;

    public PackageTelemetryJob(
        TelemetryConsent consent,
        LastSendStore lastSend,
        TelemetryReportBuilder builder,
        TelemetryClient client,
        IOptionsMonitor<PackageTelemetryOptions> options,
        TimeProvider time,
        ILogger<PackageTelemetryJob> logger)
    {
        _consent = consent;
        _lastSend = lastSend;
        _builder = builder;
        _client = client;
        _time = time;
        _logger = logger;
        Delay = options.CurrentValue.FirstRunDelay
            ?? TimeSpan.FromMinutes(5) + TimeSpan.FromMinutes(55 * Random.Shared.NextDouble());
    }

    public event EventHandler? PeriodChanged
    {
        add { }
        remove { }
    }

    public virtual event EventHandler? IgnoredDelayChanged
    {
        add { }
        remove { }
    }

    public TimeSpan Period => TimeSpan.FromHours(24);

    /// <summary>A random 5 to 60 minutes after startup, or <c>PackageTelemetry:FirstRunDelay</c> when set.</summary>
    public TimeSpan Delay { get; }

    public virtual TimeSpan IgnoredDelay => TimeSpan.FromHours(1);

    public ServerRole[] ServerRoles => [ServerRole.Single, ServerRole.SchedulingPublisher];

    /// <summary>Umbraco 17's entry point.</summary>
    public Task RunJobAsync() => RunJobAsync(CancellationToken.None);

    /// <summary>Umbraco 19's entry point.</summary>
    public virtual async Task RunJobAsync(CancellationToken cancellationToken)
    {
        try
        {
            var decision = _consent.Decide();
            if (!decision.WillSend)
            {
                _logger.LogDebug("Package telemetry sent nothing: {Reason}.", decision.Reason);
                return;
            }

            var now = _time.GetUtcNow();
            var last = _lastSend.Read();
            if (last is not null && last.AttemptedUtc <= now && now - last.AttemptedUtc < MinimumInterval)
            {
                return;
            }

            var report = await _builder.BuildAsync(decision.Level, cancellationToken);
            if (report is null)
            {
                return;
            }

            var outcome = await _client.SendAsync(report, cancellationToken);
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            _lastSend.Write(new LastSend(now, outcome.Succeeded, outcome.Description));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The site is shutting down: nothing was sent, so nothing is recorded.
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Package telemetry failed to run.");
        }
    }
}
