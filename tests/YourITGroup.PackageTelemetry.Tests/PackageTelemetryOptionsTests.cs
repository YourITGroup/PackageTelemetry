using Microsoft.Extensions.Configuration;

namespace YourITGroup.PackageTelemetry.Tests;

public class PackageTelemetryOptionsTests
{
    [Fact]
    public void Binds_from_the_PackageTelemetry_section()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["PackageTelemetry:Disabled"] = "true",
            ["PackageTelemetry:SendInDevelopment"] = "true",
            ["PackageTelemetry:Endpoint"] = "https://example.test/r",
            ["PackageTelemetry:FirstRunDelay"] = "00:00:30",
            ["PackageTelemetry:Packages:OpenOrClosed:Disabled"] = "true",
        }).Build();

        var options = config.GetSection(PackageTelemetryOptions.SectionName).Get<PackageTelemetryOptions>()!;

        options.Disabled.Should().BeTrue();
        options.SendInDevelopment.Should().BeTrue();
        options.Endpoint.Should().Be("https://example.test/r");
        options.FirstRunDelay.Should().Be(TimeSpan.FromSeconds(30));
        options.IsPackageDisabled("openorclosed").Should().BeTrue();
        options.IsPackageDisabled("Other").Should().BeFalse();
    }

    [Fact]
    public void Defaults_send_to_the_placeholder_and_not_from_development()
    {
        var options = new PackageTelemetryOptions();

        options.Disabled.Should().BeFalse();
        options.SendInDevelopment.Should().BeFalse();
        options.Endpoint.Should().Be(PackageTelemetryOptions.DefaultEndpoint);
        options.FirstRunDelay.Should().BeNull();
        options.IsPackageDisabled("OpenOrClosed").Should().BeFalse();
    }
}
