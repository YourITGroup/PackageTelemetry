using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Telemetry;
using Umbraco.Cms.Infrastructure.BackgroundJobs;
using YourITGroup.PackageTelemetry.Dashboard;
using YourITGroup.PackageTelemetry.Reporting;
using YourITGroup.PackageTelemetry.Sending;
using YourITGroup.PackageTelemetry.Tests.Support;

namespace YourITGroup.PackageTelemetry.Tests;

public class RegistrationTests
{
    private readonly ServiceCollection _services = new();
    private readonly IUmbracoBuilder _builder = Substitute.For<IUmbracoBuilder>();

    public RegistrationTests()
    {
        _builder.Services.Returns(_services);
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["PackageTelemetry:Endpoint"] = "https://example.test/r",
        }).Build();
        _builder.Config.Returns(config);
        _services.AddSingleton<IConfiguration>(config);
    }

    private sealed class ProviderA() : FakeProvider("A", "1.0.0");

    private sealed class ProviderB() : FakeProvider("B", "2.0.0");

    private sealed class ProviderThatCannotBeCreated : FakeProvider
    {
        public ProviderThatCannotBeCreated() : base("Broken", "1.0.0") => throw new InvalidOperationException("its options failed validation");
    }

    private void AddUmbracoServices()
    {
        _services.AddSingleton(Substitute.For<IMetricsConsentService>());
        _services.AddSingleton(Substitute.For<IKeyValueService>());
        _services.AddSingleton(Substitute.For<ISiteIdentifierService>());
        _services.AddSingleton(Substitute.For<IUmbracoVersion>());
        _services.AddSingleton(Substitute.For<IHostEnvironment>());
    }

    [Fact]
    public void A_provider_that_cannot_be_created_costs_only_its_own_package()
    {
        AddUmbracoServices();
        _builder.AddPackageTelemetry<ProviderThatCannotBeCreated>();
        _builder.AddPackageTelemetry<ProviderB>();
        using var provider = _services.BuildServiceProvider();

        // Umbraco builds every recurring job, and every startup handler, while the site starts.
        provider.Invoking(p => p.GetServices<IRecurringBackgroundJob>().ToList()).Should().NotThrow();
        provider.Invoking(p => p.GetServices<INotificationHandler<UmbracoApplicationStartedNotification>>().ToList()).Should().NotThrow();
        provider.GetRequiredService<TelemetryReportBuilder>().DistinctProviders().Select(p => p.PackageId).Should().Equal("B");
    }

    [Fact]
    public void Two_packages_register_two_providers_and_one_job()
    {
        _builder.AddPackageTelemetry<ProviderA>();
        _builder.AddPackageTelemetry<ProviderB>();

        _services.Count(d => d.ServiceType == typeof(IPackageTelemetryProvider)).Should().Be(2);
        _services.Should().ContainSingle(d => d.ServiceType == typeof(IRecurringBackgroundJob) && d.ImplementationType == typeof(PackageTelemetryJob));
        _services.Should().ContainSingle(d => d.ServiceType == typeof(INotificationHandler<UmbracoApplicationStartedNotification>)
            && d.ImplementationType == typeof(PackageTelemetryStartupLog));
    }

    [Fact]
    public void Registering_the_same_provider_twice_is_harmless()
    {
        _builder.AddPackageTelemetry<ProviderA>();
        _builder.AddPackageTelemetry<ProviderA>();

        _services.Should().ContainSingle(d => d.ServiceType == typeof(IPackageTelemetryProvider));
    }

    [Fact]
    public void The_http_client_times_out_after_10_seconds()
    {
        _builder.AddPackageTelemetry<ProviderA>();

        using var provider = _services.BuildServiceProvider();

        provider.GetRequiredService<IHttpClientFactory>().CreateClient(TelemetryClient.HttpClientName)
            .Timeout.Should().Be(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public void Everything_resolves_from_the_container()
    {
        _services.AddSingleton(Substitute.For<IMetricsConsentService>());
        _services.AddSingleton(Substitute.For<IKeyValueService>());
        _services.AddSingleton(Substitute.For<ISiteIdentifierService>());
        _services.AddSingleton(Substitute.For<IUmbracoVersion>());
        _services.AddSingleton(Substitute.For<IHostEnvironment>());
        _builder.AddPackageTelemetry<ProviderA>();
        _builder.AddPackageTelemetry<ProviderB>();

        using var provider = _services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        provider.GetServices<IPackageTelemetryProvider>().Select(p => p.GetType()).Should().Equal(typeof(ProviderA), typeof(ProviderB));
        provider.GetServices<IRecurringBackgroundJob>().Should().ContainSingle().Which.Should().BeOfType<PackageTelemetryJob>();
        provider.GetServices<INotificationHandler<UmbracoApplicationStartedNotification>>().Should().ContainSingle();
        provider.GetRequiredService<IOptionsMonitor<PackageTelemetryOptions>>().CurrentValue.Endpoint.Should().Be("https://example.test/r");
        provider.GetRequiredService<IPackageTelemetryStatusService>().Should().BeOfType<PackageTelemetryStatusService>();
        provider.GetRequiredService<TimeProvider>().Should().BeSameAs(TimeProvider.System);
    }
}
