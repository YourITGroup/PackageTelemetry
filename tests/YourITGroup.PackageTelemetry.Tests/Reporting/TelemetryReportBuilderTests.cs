using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Configuration;
using Umbraco.Cms.Core.Semver;
using Umbraco.Cms.Core.Telemetry;
using YourITGroup.PackageTelemetry.Reporting;
using YourITGroup.PackageTelemetry.Tests.Support;

namespace YourITGroup.PackageTelemetry.Tests.Reporting;

public class TelemetryReportBuilderTests
{
    private static readonly Guid SiteId = Guid.Parse("0403e47e-efe7-4cf2-8e97-148681dafc10");

    private readonly PackageTelemetryOptions _options = new();
    private readonly ISiteIdentifierService _siteIdentifier = Substitute.For<ISiteIdentifierService>();
    private readonly IUmbracoVersion _umbracoVersion = Substitute.For<IUmbracoVersion>();
    private readonly TestLogger<TelemetryReportBuilder> _logger = new();

    public TelemetryReportBuilderTests()
    {
        _siteIdentifier.TryGetOrCreateSiteIdentifier(out Arg.Any<Guid>())
            .Returns(call => { call[0] = SiteId; return true; });
        _umbracoVersion.SemanticVersion.Returns(new SemVersion(17, 9, 0));
    }

    private TelemetryReportBuilder Builder(params IPackageTelemetryProvider[] providers) =>
        new(providers, new StaticOptionsMonitor<PackageTelemetryOptions>(_options), _siteIdentifier, _umbracoVersion, _logger);

    private static TelemetryFeature Basic(string key, TelemetryValue value) => new(key, value, TelemetryLevel.Basic);

    private static TelemetryFeature Detailed(string key, TelemetryValue value) => new(key, value, TelemetryLevel.Detailed);

    [Fact]
    public async Task Basic_sends_only_Basic_features()
    {
        var report = await Builder(new FakeProvider("A", "1.0.0", Basic("a.basic", true), Detailed("a.detailed", true)))
            .BuildAsync(TelemetryLevel.Basic, CancellationToken.None);

        report!.TelemetryLevel.Should().Be(TelemetryLevel.Basic);
        report.Packages.Single().Features.Keys.Should().Equal("a.basic");
    }

    [Fact]
    public async Task Detailed_sends_Basic_and_Detailed_features()
    {
        var report = await Builder(new FakeProvider("A", "1.0.0", Basic("a.basic", true), Detailed("a.detailed", 3)))
            .BuildAsync(TelemetryLevel.Detailed, CancellationToken.None);

        report!.TelemetryLevel.Should().Be(TelemetryLevel.Detailed);
        report.Packages.Single().Features.Keys.Should().Equal("a.basic", "a.detailed");
    }

    [Fact]
    public async Task Minimal_builds_nothing()
    {
        var provider = new FakeProvider("A", "1.0.0", Basic("a", true));

        var report = await Builder(provider).BuildAsync(TelemetryLevel.Minimal, CancellationToken.None);

        report.Should().BeNull();
        provider.Calls.Should().Be(0);
    }

    [Fact]
    public async Task A_disabled_package_is_left_out_entirely()
    {
        _options.Packages["A"] = new PackageTelemetryPackageOptions { Disabled = true };
        var a = new FakeProvider("A", "1.0.0", Basic("a", true));

        var report = await Builder(a, new FakeProvider("B", "2.0.0", Basic("b", true)))
            .BuildAsync(TelemetryLevel.Detailed, CancellationToken.None);

        report!.Packages.Select(p => p.Id).Should().Equal("B");
        a.Calls.Should().Be(0);
    }

    [Fact]
    public async Task No_packages_left_means_no_report()
    {
        _options.Packages["A"] = new PackageTelemetryPackageOptions { Disabled = true };

        (await Builder(new FakeProvider("A", "1.0.0")).BuildAsync(TelemetryLevel.Detailed, CancellationToken.None)).Should().BeNull();
        (await Builder().BuildAsync(TelemetryLevel.Detailed, CancellationToken.None)).Should().BeNull();
    }

    [Fact]
    public async Task No_site_id_means_no_report()
    {
        _siteIdentifier.TryGetOrCreateSiteIdentifier(out Arg.Any<Guid>()).Returns(false);

        (await Builder(new FakeProvider("A", "1.0.0")).BuildAsync(TelemetryLevel.Detailed, CancellationToken.None)).Should().BeNull();
    }

    [Fact]
    public async Task A_throwing_provider_is_skipped_and_the_others_send()
    {
        var report = await Builder(new ThrowingProvider("A"), new FakeProvider("B", "2.0.0", Basic("b", true)))
            .BuildAsync(TelemetryLevel.Detailed, CancellationToken.None);

        report!.Packages.Select(p => p.Id).Should().Equal("B");
        _logger.At(LogLevel.Warning).Should().ContainSingle(m => m.Contains("A"));
    }

    [Fact]
    public async Task A_cancelled_build_throws_rather_than_skipping_the_provider()
    {
        using var cts = new CancellationTokenSource();
        var provider = new CancellingProvider(cts);

        var act = () => Builder(provider).BuildAsync(TelemetryLevel.Detailed, cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task Invalid_features_are_dropped_and_the_rest_kept()
    {
        var report = await Builder(new FakeProvider("A", "1.0.0",
                Basic("Bad.Key", true), Basic("a.number", 1_000_001), Basic("a.text", new string('x', 101)), Basic("a.good", 1)))
            .BuildAsync(TelemetryLevel.Detailed, CancellationToken.None);

        report!.Packages.Single().Features.Keys.Should().Equal("a.good");
        var warnings = _logger.At(LogLevel.Warning).ToList();
        warnings.Should().HaveCount(3);
        warnings.Should().OnlyContain(m => m.Contains("A"));
        warnings.Should().Contain(m => m.Contains("a.number") && m.Contains("above 1000000"));
    }

    [Fact]
    public async Task Malformed_provider_output_does_not_stop_the_report()
    {
        var report = await Builder(
                new FakeProvider("Nulls", "1.0.0") { ReturnNull = true },
                new FakeProvider("A", "1.0.0",
                    null!,
                    new TelemetryFeature(null!, true, TelemetryLevel.Basic),
                    new TelemetryFeature("a.nullvalue", null!, TelemetryLevel.Basic),
                    Basic("a", 1),
                    Basic("a", 2),
                    Basic("b", true)))
            .BuildAsync(TelemetryLevel.Detailed, CancellationToken.None);

        report!.Packages.Select(p => p.Id).Should().Equal("Nulls", "A");
        report.Packages[0].Features.Should().BeEmpty();
        var a = report.Packages[1].Features;
        a.Keys.Should().Equal("a", "b");
        a["a"].Should().Be(TelemetryValue.Of(1));
        _logger.At(LogLevel.Warning).Should().HaveCount(5);
    }

    [Fact]
    public async Task A_feature_list_that_throws_while_read_costs_only_its_own_package()
    {
        var report = await Builder(new ListThrowsProvider(), new FakeProvider("B", "2.0.0", Basic("b", true)))
            .BuildAsync(TelemetryLevel.Detailed, CancellationToken.None);

        report!.Packages.Select(p => p.Id).Should().Equal("B");
        _logger.At(LogLevel.Warning).Should().ContainSingle(m => m.Contains("Lazy"));
    }

    [Fact]
    public async Task A_version_that_throws_when_read_again_costs_only_its_own_package()
    {
        var report = await Builder(new FlakyVersionProvider(), new FakeProvider("B", "2.0.0", Basic("b", true)))
            .BuildAsync(TelemetryLevel.Detailed, CancellationToken.None);

        report!.Packages.Select(p => p.Id).Should().Equal("B");
    }

    [Fact]
    public async Task Features_after_the_50th_are_dropped()
    {
        var features = Enumerable.Range(1, 55).Select(i => Basic($"f{i}", i)).ToArray();

        var report = await Builder(new FakeProvider("A", "1.0.0", features)).BuildAsync(TelemetryLevel.Detailed, CancellationToken.None);

        report!.Packages.Single().Features.Keys.Should().Equal(Enumerable.Range(1, 50).Select(i => $"f{i}"));
        _logger.At(LogLevel.Warning).Should().ContainSingle(m => m.Contains("50"));
    }

    [Fact]
    public async Task A_package_with_no_features_still_reports_its_version()
    {
        var report = await Builder(new FakeProvider("A", "1.2.3")).BuildAsync(TelemetryLevel.Basic, CancellationToken.None);

        report!.Packages.Should().ContainSingle();
        report.Packages[0].Version.Should().Be("1.2.3");
        report.Packages[0].Features.Should().BeEmpty();
    }

    [Fact]
    public async Task The_same_package_id_twice_keeps_the_first()
    {
        var builder = Builder(new FakeProvider("OpenOrClosed", "17.6.0"), new FakeProvider("openorclosed", "99.0.0"));

        var report = await builder.BuildAsync(TelemetryLevel.Basic, CancellationToken.None);

        report!.Packages.Should().ContainSingle();
        report.Packages[0].Version.Should().Be("17.6.0");
        _logger.At(LogLevel.Warning).Should().ContainSingle(m => m.Contains("openorclosed"));
        builder.DistinctProviders().Select(p => p.PackageVersion).Should().Equal("17.6.0");
    }

    [Fact]
    public async Task A_provider_without_an_id_or_version_is_skipped()
    {
        var report = await Builder(new FakeProvider(null!, "1.0.0"), new FakeProvider("A", null!), new FakeProvider("B", "2.0.0"))
            .BuildAsync(TelemetryLevel.Basic, CancellationToken.None);

        report!.Packages.Select(p => p.Id).Should().Equal("B");
        _logger.At(LogLevel.Warning).Should().HaveCount(2);
    }

    [Fact]
    public async Task An_oversized_report_empties_the_largest_packages_features_until_it_fits()
    {
        var big = Enumerable.Range(1, 50)
            .Select(i => Basic($"list{i}", Enumerable.Range(1, 100).Select(_ => new string('x', 100)).ToArray()))
            .ToArray();

        var report = await Builder(new FakeProvider("A", "1.0.0", big), new FakeProvider("B", "2.0.0", Basic("b", true)))
            .BuildAsync(TelemetryLevel.Detailed, CancellationToken.None);

        TelemetryJson.ByteCount(report!).Should().BeLessThanOrEqualTo(ContractLimits.MaxBodyBytes);
        report!.Packages.Select(p => p.Id).Should().Equal("A", "B");
        report.Packages[0].Version.Should().Be("1.0.0");
        report.Packages[0].Features.Should().BeEmpty();
        report.Packages[1].Features["b"].Should().Be(TelemetryValue.Of(true));
        _logger.At(LogLevel.Warning).Should().ContainSingle(m => m.Contains("A") && m.Contains("32"));
    }

    [Fact]
    public async Task Envelope_carries_site_versions_and_schema()
    {
        var report = await Builder(new FakeProvider("A", "1.0.0")).BuildAsync(TelemetryLevel.Basic, CancellationToken.None);

        report!.SchemaVersion.Should().Be(1);
        report.SiteId.Should().Be(SiteId);
        report.UmbracoVersion.Should().Be("17.9.0");
        report.DotnetVersion.Should().Be(Environment.Version.ToString());
    }

    [Fact]
    public async Task The_Umbraco_version_keeps_a_prerelease_and_drops_build_metadata()
    {
        _umbracoVersion.SemanticVersion.Returns(new SemVersion(19, 0, 0, "rc1", "build.42"));

        var report = await Builder(new FakeProvider("A", "1.0.0")).BuildAsync(TelemetryLevel.Basic, CancellationToken.None);

        report!.UmbracoVersion.Should().Be("19.0.0-rc1");
    }

    private sealed class ListThrowsProvider() : FakeProvider("Lazy", "1.0.0")
    {
        public override Task<IReadOnlyList<TelemetryFeature>> GetFeaturesAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TelemetryFeature>>(new ThrowingList());
    }

    private sealed class ThrowingList : IReadOnlyList<TelemetryFeature>
    {
        public int Count => 1;

        public TelemetryFeature this[int index] => throw new InvalidOperationException("lazy read failed");

        public IEnumerator<TelemetryFeature> GetEnumerator() => throw new InvalidOperationException("lazy read failed");

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    /// <summary>Its version reads once, then throws: a getter with state.</summary>
    private sealed class FlakyVersionProvider : IPackageTelemetryProvider
    {
        private int _reads;

        public string PackageId => "Flaky";

        public string PackageVersion => _reads++ == 0 ? "1.0.0" : throw new InvalidOperationException("second read");

        public Task<IReadOnlyList<TelemetryFeature>> GetFeaturesAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TelemetryFeature>>([]);
    }

    private sealed class CancellingProvider(CancellationTokenSource cts) : FakeProvider("A", "1.0.0")
    {
        public override Task<IReadOnlyList<TelemetryFeature>> GetFeaturesAsync(CancellationToken cancellationToken)
        {
            cts.Cancel();
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<IReadOnlyList<TelemetryFeature>>([]);
        }
    }
}
