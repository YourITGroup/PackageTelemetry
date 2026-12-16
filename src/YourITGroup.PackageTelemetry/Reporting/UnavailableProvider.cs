using YourITGroup.PackageTelemetry.Contract;

namespace YourITGroup.PackageTelemetry.Reporting;

/// <summary>Stands in for a provider whose constructor threw. The builder logs it and leaves it out.</summary>
internal sealed class UnavailableProvider(Type providerType, Exception error) : IPackageTelemetryProvider
{
    public Type ProviderType { get; } = providerType;

    public Exception Error { get; } = error;

    public string PackageId => throw new InvalidOperationException($"{ProviderType.FullName} could not be created.", Error);

    public string PackageVersion => throw new InvalidOperationException($"{ProviderType.FullName} could not be created.", Error);

    public Task<IReadOnlyList<TelemetryFeature>> GetFeaturesAsync(CancellationToken cancellationToken) =>
        throw new InvalidOperationException($"{ProviderType.FullName} could not be created.", Error);
}
