using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Extensions;
using YourITGroup.PackageTelemetry;
using YourITGroup.PackageTelemetry.Dashboard;
using YourITGroup.PackageTelemetry.Reporting;
using YourITGroup.PackageTelemetry.Sending;

// Beside Umbraco's own builder extensions, so a package's composer finds it without another using.
namespace Umbraco.Cms.Core.DependencyInjection;

public static class PackageTelemetryBuilderExtensions
{
    /// <summary>
    /// Adds a package's telemetry provider. The first call, from whichever package, also registers the
    /// shared sender: one daily job, one HTTP client and one dashboard for every package.
    /// </summary>
    public static IUmbracoBuilder AddPackageTelemetry<TProvider>(this IUmbracoBuilder builder)
        where TProvider : class, IPackageTelemetryProvider
    {
        var services = builder.Services;
        if (!services.Any(d => d.ServiceType == typeof(ProviderRegistration<TProvider>)))
        {
            services.AddSingleton<ProviderRegistration<TProvider>>();
            services.AddSingleton<IPackageTelemetryProvider>(CreateProvider<TProvider>);
        }

        if (services.Any(d => d.ServiceType == typeof(SharedServicesMarker)))
        {
            return builder;
        }

        services.AddSingleton<SharedServicesMarker>();
        services.AddOptions<PackageTelemetryOptions>().BindConfiguration(PackageTelemetryOptions.SectionName);
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<TelemetryReportBuilder>();
        services.AddSingleton<TelemetryConsent>();
        services.AddSingleton<LastSendStore>();
        services.AddSingleton<TelemetryClient>();
        services.AddSingleton<IPackageTelemetryStatusService, PackageTelemetryStatusService>();
        services.AddHttpClient(TelemetryClient.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(10));
        services.AddRecurringBackgroundJob<PackageTelemetryJob>();
        builder.AddNotificationHandler<UmbracoApplicationStartedNotification, PackageTelemetryStartupLog>();

        return builder;
    }

    /// <summary>
    /// Umbraco builds every recurring job while the site starts, and with it every provider. A provider
    /// whose constructor throws must cost only its own package, not the site's background jobs.
    /// </summary>
    private static IPackageTelemetryProvider CreateProvider<TProvider>(IServiceProvider services)
        where TProvider : class, IPackageTelemetryProvider
    {
        try
        {
            return ActivatorUtilities.CreateInstance<TProvider>(services);
        }
        catch (Exception ex)
        {
            return new UnavailableProvider(typeof(TProvider), ex);
        }
    }

    /// <summary>Present once <typeparamref name="TProvider"/> is registered, so a second call adds nothing.</summary>
    private sealed class ProviderRegistration<TProvider>;

    /// <summary>Present once the shared services are registered.</summary>
    private sealed class SharedServicesMarker;
}
