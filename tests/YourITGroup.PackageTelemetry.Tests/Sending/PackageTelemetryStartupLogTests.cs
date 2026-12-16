using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Configuration;
using Umbraco.Cms.Core.Semver;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Telemetry;
using YourITGroup.PackageTelemetry.Reporting;
using YourITGroup.PackageTelemetry.Sending;
using YourITGroup.PackageTelemetry.Tests.Support;
using UmbracoLevel = Umbraco.Cms.Core.Models.TelemetryLevel;

namespace YourITGroup.PackageTelemetry.Tests.Sending;

public class PackageTelemetryStartupLogTests
{
    private readonly PackageTelemetryOptions _options = new() { Endpoint = "https://example.test/r" };
    private readonly IMetricsConsentService _consent = Substitute.For<IMetricsConsentService>();
    private readonly TestLogger<PackageTelemetryStartupLog> _logger = new();

    public PackageTelemetryStartupLogTests() => _consent.GetConsentLevel().Returns(UmbracoLevel.Basic);

    private void Handle(params IPackageTelemetryProvider[] providers)
    {
        var monitor = new StaticOptionsMonitor<PackageTelemetryOptions>(_options);
        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns(Environments.Production);
        var builder = new TelemetryReportBuilder(providers, monitor, Substitute.For<ISiteIdentifierService>(),
            Substitute.For<IUmbracoVersion>(), new TestLogger<TelemetryReportBuilder>());

        new PackageTelemetryStartupLog(new TelemetryConsent(_consent, monitor, environment), builder, monitor, _logger)
            .Handle(null!);
    }

    [Fact]
    public void Logs_once_what_will_report()
    {
        Handle(new FakeProvider("A", "1.0.0"), new FakeProvider("B", "2.0.0"));

        var entry = _logger.Entries.Should().ContainSingle().Subject;
        entry.Level.Should().Be(LogLevel.Information);
        entry.Message.Should().Contain("2 package(s) (A, B)").And.Contain("Basic").And.Contain(PackageTelemetryStartupLog.DocsUrl);
    }

    [Fact]
    public void A_disabled_package_is_not_named()
    {
        _options.Packages["B"] = new PackageTelemetryPackageOptions { Disabled = true };

        Handle(new FakeProvider("A", "1.0.0"), new FakeProvider("B", "2.0.0"));

        _logger.Entries.Should().ContainSingle().Which.Message.Should().Contain("1 package(s) (A)");
    }

    [Fact]
    public void Logs_why_it_is_off()
    {
        _options.Disabled = true;

        Handle(new FakeProvider("A", "1.0.0"));

        var entry = _logger.Entries.Should().ContainSingle().Subject;
        entry.Level.Should().Be(LogLevel.Information);
        entry.Message.Should().Contain("is off").And.Contain("DisabledInSettings");
    }

    [Fact]
    public void An_invalid_endpoint_is_named_as_the_reason()
    {
        _options.Endpoint = "http://example.test";

        Handle(new FakeProvider("A", "1.0.0"));

        _logger.Entries.Should().ContainSingle().Which.Message.Should().Contain("InvalidEndpoint");
    }

    [Fact]
    public void A_failure_to_read_the_level_does_not_reach_Umbraco()
    {
        _consent.GetConsentLevel().Returns(_ => throw new InvalidOperationException("no database yet"));

        FluentActions.Invoking(() => Handle(new FakeProvider("A", "1.0.0"))).Should().NotThrow();
        _logger.Entries.Should().OnlyContain(e => e.Level == LogLevel.Debug);
    }
}
