using Microsoft.Extensions.Hosting;
using Umbraco.Cms.Core.Services;
using YourITGroup.PackageTelemetry.Sending;
using YourITGroup.PackageTelemetry.Tests.Support;
using UmbracoLevel = Umbraco.Cms.Core.Models.TelemetryLevel;

namespace YourITGroup.PackageTelemetry.Tests.Sending;

public class TelemetryConsentTests
{
    private readonly IMetricsConsentService _consent = Substitute.For<IMetricsConsentService>();
    private readonly IHostEnvironment _environment = Substitute.For<IHostEnvironment>();
    private readonly PackageTelemetryOptions _options = new();

    public TelemetryConsentTests()
    {
        _consent.GetConsentLevel().Returns(UmbracoLevel.Detailed);
        _environment.EnvironmentName.Returns(Environments.Production);
    }

    private ConsentDecision Decide() =>
        new TelemetryConsent(_consent, new StaticOptionsMonitor<PackageTelemetryOptions>(_options), _environment).Decide();

    [Theory]
    [InlineData(UmbracoLevel.Basic, TelemetryLevel.Basic)]
    [InlineData(UmbracoLevel.Detailed, TelemetryLevel.Detailed)]
    public void Follows_Umbracos_level(UmbracoLevel umbraco, TelemetryLevel expected)
    {
        _consent.GetConsentLevel().Returns(umbraco);

        Decide().Should().Be(new ConsentDecision(expected, true, null));
    }

    [Fact]
    public void Minimal_blocks()
    {
        _consent.GetConsentLevel().Returns(UmbracoLevel.Minimal);

        Decide().Should().Be(new ConsentDecision(TelemetryLevel.Minimal, false, BlockReason.MinimalLevel));
    }

    [Fact]
    public void Disabled_in_settings_blocks_whatever_the_level()
    {
        _options.Disabled = true;

        Decide().Should().Be(new ConsentDecision(TelemetryLevel.Detailed, false, BlockReason.DisabledInSettings));
    }

    [Fact]
    public void Development_blocks_unless_SendInDevelopment()
    {
        _environment.EnvironmentName.Returns(Environments.Development);

        Decide().Reason.Should().Be(BlockReason.DevelopmentEnvironment);
        Decide().WillSend.Should().BeFalse();

        _options.SendInDevelopment = true;

        Decide().WillSend.Should().BeTrue();
    }

    [Theory]
    [InlineData("http://example.test/r")]
    [InlineData("/relative")]
    [InlineData("not a url")]
    [InlineData("ftp://example.test/r")]
    [InlineData("")]
    public void A_non_https_endpoint_blocks(string endpoint)
    {
        _options.Endpoint = endpoint;

        Decide().Should().Be(new ConsentDecision(TelemetryLevel.Detailed, false, BlockReason.InvalidEndpoint));
    }

    [Theory]
    [InlineData("http://localhost:5099/r")]
    [InlineData("http://127.0.0.1:5099/r")]
    [InlineData("https://example.test/r")]
    public void Https_or_loopback_http_is_allowed(string endpoint)
    {
        _options.Endpoint = endpoint;

        Decide().WillSend.Should().BeTrue();
    }
}
