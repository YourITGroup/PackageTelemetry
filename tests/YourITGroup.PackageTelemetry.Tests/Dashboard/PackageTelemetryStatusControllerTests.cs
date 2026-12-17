using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Umbraco.Cms.Core.Configuration;
using Umbraco.Cms.Core.Semver;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Telemetry;
using Umbraco.Cms.Web.Common.Authorization;
using YourITGroup.PackageTelemetry.Dashboard;
using YourITGroup.PackageTelemetry.Reporting;
using YourITGroup.PackageTelemetry.Sending;
using YourITGroup.PackageTelemetry.Tests.Support;
using UmbracoLevel = Umbraco.Cms.Core.Models.TelemetryLevel;

namespace YourITGroup.PackageTelemetry.Tests.Dashboard;

public class PackageTelemetryStatusControllerTests
{
    private static readonly Guid SiteId = Guid.Parse("0403e47e-efe7-4cf2-8e97-148681dafc10");

    private readonly PackageTelemetryOptions _options = new() { Endpoint = "https://example.test/r" };
    private readonly IMetricsConsentService _consent = Substitute.For<IMetricsConsentService>();
    private readonly Dictionary<string, string?> _values = [];
    private readonly List<IPackageTelemetryProvider> _providers =
    [
        new FakeProvider("A", "1.0.0", new TelemetryFeature("a.flag", true, TelemetryLevel.Basic), new TelemetryFeature("a.list", new[] { "AU" }, TelemetryLevel.Detailed)),
        new FakeProvider("B", "2.0.0", new TelemetryFeature("b", 1, TelemetryLevel.Basic)),
    ];

    public PackageTelemetryStatusControllerTests() => _consent.GetConsentLevel().Returns(UmbracoLevel.Basic);

    private TelemetryReportBuilder Builder()
    {
        var siteIdentifier = Substitute.For<ISiteIdentifierService>();
        siteIdentifier.TryGetOrCreateSiteIdentifier(out Arg.Any<Guid>()).Returns(call => { call[0] = SiteId; return true; });
        var umbracoVersion = Substitute.For<IUmbracoVersion>();
        umbracoVersion.SemanticVersion.Returns(new SemVersion(17, 9, 0));
        return new TelemetryReportBuilder(_providers, new StaticOptionsMonitor<PackageTelemetryOptions>(_options),
            siteIdentifier, umbracoVersion, new TestLogger<TelemetryReportBuilder>());
    }

    private async Task<PackageTelemetryStatus> Status()
    {
        var monitor = new StaticOptionsMonitor<PackageTelemetryOptions>(_options);
        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns(Environments.Production);
        var service = new PackageTelemetryStatusService(
            new TelemetryConsent(_consent, monitor, environment), Builder(), new LastSendStore(InMemoryKeyValue.Create(_values)), monitor);

        var result = await new PackageTelemetryStatusController(service).Status(CancellationToken.None);

        return (PackageTelemetryStatus)result.Should().BeOfType<OkObjectResult>().Subject.Value!;
    }

    [Fact]
    public async Task Shows_the_exact_report_when_it_will_send()
    {
        var status = await Status();

        status.UmbracoLevel.Should().Be("Basic");
        status.WillSend.Should().BeTrue();
        status.BlockReason.Should().BeNull();
        var expected = await Builder().BuildAsync(TelemetryLevel.Basic, CancellationToken.None);
        status.NextReport.Should().Be(TelemetryJson.Serialize(expected!, indented: true));
        status.NextReport.Should().NotContain("a.list");
    }

    [Fact]
    public async Task Shows_why_nothing_is_sent_and_no_json()
    {
        _consent.GetConsentLevel().Returns(UmbracoLevel.Minimal);

        var status = await Status();

        status.UmbracoLevel.Should().Be("Minimal");
        status.WillSend.Should().BeFalse();
        status.BlockReason.Should().Be("MinimalLevel");
        status.NextReport.Should().BeNull();
        status.Packages.Select(p => p.Id).Should().Equal("A", "B");
    }

    [Fact]
    public async Task Lists_disabled_packages_as_disabled()
    {
        _options.Packages["b"] = new PackageTelemetryPackageOptions { Disabled = true };

        var status = await Status();

        status.Packages.Should().Equal(
            new PackageTelemetryPackageStatus("A", "1.0.0", false),
            new PackageTelemetryPackageStatus("B", "2.0.0", true));
        status.NextReport.Should().NotContain("\"B\"");
    }

    [Fact]
    public async Task Shows_the_last_send()
    {
        var attempted = new DateTimeOffset(2026, 12, 17, 3, 0, 0, TimeSpan.Zero);
        new LastSendStore(InMemoryKeyValue.Create(_values)).Write(new LastSend(attempted, false, "HTTP 500"));

        var status = await Status();

        status.LastSend.Should().Be(new PackageTelemetryLastSend(attempted, false, "HTTP 500"));
    }

    [Fact]
    public async Task No_last_send_shows_as_null()
    {
        (await Status()).LastSend.Should().BeNull();
    }

    [Fact]
    public void Requires_settings_section_access()
    {
        // The base controller adds back-office access; this one narrows it to the Settings section.
        typeof(PackageTelemetryStatusController).GetCustomAttributes<AuthorizeAttribute>(inherit: false)
            .Should().ContainSingle().Which.Policy.Should().Be(AuthorizationPolicies.SectionAccessSettings);
    }
}
