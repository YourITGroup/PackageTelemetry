using System.Text.Json;
using Umbraco.Cms.Core.Services;

namespace YourITGroup.PackageTelemetry.Sending;

/// <summary>The last attempt to send: when, whether it worked, and what came back.</summary>
internal sealed record LastSend(DateTimeOffset AttemptedUtc, bool Succeeded, string Outcome);

/// <summary>
/// Keeps the last attempt in Umbraco's key-value store, in the database, so it survives restarts and
/// every server of a load-balanced site sees it.
/// </summary>
internal sealed class LastSendStore(IKeyValueService keyValue)
{
    public const string Key = "PackageTelemetry.LastSend";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>The last attempt, or null when there is none or it can't be read.</summary>
    public LastSend? Read()
    {
        var value = keyValue.GetValue(Key);
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        try
        {
            var lastSend = JsonSerializer.Deserialize<LastSend>(value, Json);
            return lastSend is { Outcome: not null } ? lastSend : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public void Write(LastSend lastSend) => keyValue.SetValue(Key, JsonSerializer.Serialize(lastSend, Json));
}
