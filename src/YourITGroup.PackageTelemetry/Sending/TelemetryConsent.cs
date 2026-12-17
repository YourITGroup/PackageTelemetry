using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Services;
using YourITGroup.PackageTelemetry.Contract;

namespace YourITGroup.PackageTelemetry.Sending;

/// <summary>Why nothing is sent. Checked in this order; the first that applies wins.</summary>
internal enum BlockReason
{
    DisabledInSettings,
    MinimalLevel,
    DevelopmentEnvironment,
    InvalidEndpoint,
}

/// <summary>The level the site allows, and whether a report goes out at all.</summary>
internal sealed record ConsentDecision(TelemetryLevel Level, bool WillSend, BlockReason? Reason);

/// <summary>Decides from Umbraco's telemetry level, appsettings and the environment whether to send.</summary>
internal sealed class TelemetryConsent(
    IMetricsConsentService consent,
    IOptionsMonitor<PackageTelemetryOptions> options,
    IHostEnvironment environment)
{
    public ConsentDecision Decide()
    {
        var settings = options.CurrentValue;

        // Umbraco's level, mapped by name. An unknown name sends nothing.
        var level = Enum.TryParse<TelemetryLevel>(consent.GetConsentLevel().ToString(), out var parsed)
            ? parsed
            : TelemetryLevel.Minimal;

        BlockReason? reason =
            settings.Disabled ? BlockReason.DisabledInSettings
            : level == TelemetryLevel.Minimal ? BlockReason.MinimalLevel
            : environment.IsDevelopment() && !settings.SendInDevelopment ? BlockReason.DevelopmentEnvironment
            : !IsAllowedEndpoint(settings.Endpoint) ? BlockReason.InvalidEndpoint
            : null;

        return new ConsentDecision(level, reason is null, reason);
    }

    /// <summary>An absolute https address, or http to the local machine (for a local receiver).</summary>
    internal static bool IsAllowedEndpoint(string? endpoint) =>
        Uri.TryCreate(endpoint, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttps || (uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback));
}
