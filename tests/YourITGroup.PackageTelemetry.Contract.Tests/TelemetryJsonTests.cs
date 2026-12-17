using System.Text;
using System.Text.Json;

namespace YourITGroup.PackageTelemetry.Contract.Tests;

public class TelemetryJsonTests
{
    private static TelemetryReport Sample(IReadOnlyDictionary<string, TelemetryValue>? features = null) =>
        new(1, Guid.Parse("0403e47e-efe7-4cf2-8e97-148681dafc10"), "17.9.0", "10.0.1",
            TelemetryLevel.Detailed,
            [new PackageReport("OpenOrClosed", "17.6.0", features ?? new Dictionary<string, TelemetryValue>
            {
                ["editors.holidays"] = 2,
                ["holidays.source"] = "Rules",
                ["holidays.ruleKinds"] = new[] { "easter", "weekday" },
                ["holidays.regionReferences"] = true,
            })]);

    [Fact]
    public void Serialises_the_spec_sample()
    {
        TelemetryJson.Serialize(Sample()).Should().Be(
            """{"schemaVersion":1,"siteId":"0403e47e-efe7-4cf2-8e97-148681dafc10","umbracoVersion":"17.9.0","dotnetVersion":"10.0.1","telemetryLevel":"Detailed","packages":[{"id":"OpenOrClosed","version":"17.6.0","features":{"editors.holidays":2,"holidays.source":"Rules","holidays.ruleKinds":["easter","weekday"],"holidays.regionReferences":true}}]}""");
    }

    [Fact]
    public void Indented_differs_only_in_whitespace()
    {
        var indented = TelemetryJson.Serialize(Sample(), indented: true);
        indented.Should().Contain("\n");
        TelemetryJson.Serialize(TelemetryJson.Deserialize(indented)!).Should().Be(TelemetryJson.Serialize(Sample()));
    }

    [Fact]
    public void Deserialises_what_it_serialises()
    {
        var original = Sample();
        var back = TelemetryJson.Deserialize(TelemetryJson.Serialize(original))!;

        back.SchemaVersion.Should().Be(original.SchemaVersion);
        back.SiteId.Should().Be(original.SiteId);
        back.UmbracoVersion.Should().Be(original.UmbracoVersion);
        back.DotnetVersion.Should().Be(original.DotnetVersion);
        back.TelemetryLevel.Should().Be(original.TelemetryLevel);
        back.Packages.Should().HaveCount(1);
        back.Packages[0].Id.Should().Be("OpenOrClosed");
        back.Packages[0].Version.Should().Be("17.6.0");
        back.Packages[0].Features.Should().HaveCount(4);
        foreach (var (key, value) in original.Packages[0].Features)
        {
            back.Packages[0].Features[key].Should().Be(value);
        }
    }

    [Fact]
    public void Feature_keys_keep_their_case()
    {
        TelemetryJson.Serialize(Sample()).Should().Contain("\"holidays.ruleKinds\"");
    }

    [Theory]
    [InlineData("""{"a":{"b":1}}""")]
    [InlineData("""{"a":1.5}""")]
    [InlineData("""{"a":null}""")]
    [InlineData("""{"a":[1]}""")]
    [InlineData("""{"a":[["x"]]}""")]
    public void A_nested_object_or_a_fraction_is_not_a_feature_value(string features)
    {
        var json = $$"""{"schemaVersion":1,"siteId":"0403e47e-efe7-4cf2-8e97-148681dafc10","umbracoVersion":"17.9.0","dotnetVersion":"10.0.1","telemetryLevel":"Basic","packages":[{"id":"A","version":"1.0.0","features":{{features}}}]}""";
        FluentActions.Invoking(() => TelemetryJson.Deserialize(json)).Should().Throw<JsonException>();
    }

    [Fact]
    public void ByteCount_counts_utf8_bytes_of_the_compact_form()
    {
        var report = Sample(new Dictionary<string, TelemetryValue> { ["a"] = "é" });
        TelemetryJson.ByteCount(report).Should().Be(Encoding.UTF8.GetByteCount(TelemetryJson.Serialize(report)));
        TelemetryJson.ByteCount(report).Should().BeGreaterThan(TelemetryJson.Serialize(report).Length);
    }

    [Fact]
    public void Levels_serialise_by_name()
    {
        TelemetryJson.Serialize(Sample() with { TelemetryLevel = TelemetryLevel.Basic }).Should().Contain("\"telemetryLevel\":\"Basic\"");
    }
}
