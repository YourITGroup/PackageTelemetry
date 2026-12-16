namespace YourITGroup.PackageTelemetry.Tests.Support;

internal class FakeProvider(string id, string version, params TelemetryFeature[] features) : IPackageTelemetryProvider
{
    public string PackageId { get; } = id;

    public string PackageVersion { get; } = version;

    /// <summary>When set, returned instead of the features, so a test can return a null list.</summary>
    public bool ReturnNull { get; init; }

    public int Calls { get; private set; }

    public virtual Task<IReadOnlyList<TelemetryFeature>> GetFeaturesAsync(CancellationToken cancellationToken)
    {
        Calls++;
        return Task.FromResult(ReturnNull ? null! : (IReadOnlyList<TelemetryFeature>)features);
    }
}

internal sealed class ThrowingProvider(string id) : FakeProvider(id, "1.0.0")
{
    public override Task<IReadOnlyList<TelemetryFeature>> GetFeaturesAsync(CancellationToken cancellationToken) =>
        throw new InvalidOperationException("the provider broke");
}

/// <summary>Options that never change, for <c>IOptionsMonitor</c>.</summary>
internal sealed class StaticOptionsMonitor<T>(T value) : Microsoft.Extensions.Options.IOptionsMonitor<T>
{
    public T CurrentValue { get; set; } = value;

    public T Get(string? name) => CurrentValue;

    public IDisposable? OnChange(Action<T, string?> listener) => null;
}
