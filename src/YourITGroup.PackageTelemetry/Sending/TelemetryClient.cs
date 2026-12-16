using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using YourITGroup.PackageTelemetry.Contract;

namespace YourITGroup.PackageTelemetry.Sending;

/// <summary>How a send went, such as <c>HTTP 202</c>, <c>HTTP 500</c>, <c>Timed out</c> or <c>Network error</c>.</summary>
internal sealed record SendOutcome(bool Succeeded, string Description);

/// <summary>POSTs the report. Never throws, except when the caller's own token is cancelled.</summary>
internal sealed class TelemetryClient(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<PackageTelemetryOptions> options,
    ILogger<TelemetryClient> logger)
{
    public const string HttpClientName = "YourITGroup.PackageTelemetry";

    public async Task<SendOutcome> SendAsync(TelemetryReport report, CancellationToken cancellationToken)
    {
        var endpoint = options.CurrentValue.Endpoint;
        SendOutcome outcome;
        try
        {
            using var client = httpClientFactory.CreateClient(HttpClientName);
            using var content = new StringContent(TelemetryJson.Serialize(report), Encoding.UTF8, "application/json");
            using var response = await client.PostAsync(endpoint, content, cancellationToken);
            var status = (int)response.StatusCode;
            outcome = new SendOutcome(response.IsSuccessStatusCode, "HTTP " + status.ToString(CultureInfo.InvariantCulture));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException ex)
        {
            logger.LogDebug(ex, "Package telemetry timed out sending to {Endpoint}.", endpoint);
            return new SendOutcome(false, "Timed out");
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "Package telemetry could not reach {Endpoint}.", endpoint);
            return new SendOutcome(false, "Network error");
        }

        if (!outcome.Succeeded)
        {
            logger.LogDebug("Package telemetry was refused by {Endpoint}: {Outcome}.", endpoint, outcome.Description);
        }

        return outcome;
    }
}
