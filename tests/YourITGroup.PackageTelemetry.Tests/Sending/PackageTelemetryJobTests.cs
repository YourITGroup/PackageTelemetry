using System.Net;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Umbraco.Cms.Core.Configuration;
using Umbraco.Cms.Core.Semver;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Core.Telemetry;
using YourITGroup.PackageTelemetry.Reporting;
using YourITGroup.PackageTelemetry.Sending;
using YourITGroup.PackageTelemetry.Tests.Support;
using UmbracoLevel = Umbraco.Cms.Core.Models.TelemetryLevel;

namespace YourITGroup.PackageTelemetry.Tests.Sending;

public class PackageTelemetryJobTests
{
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 17, 9, 0, 0, TimeSpan.Zero));
    private readonly PackageTelemetryOptions _options = new() { Endpoint = "https://example.test/report" };
    private readonly IMetricsConsentService _consent = Substitute.For<IMetricsConsentService>();
    private readonly Dictionary<string, string?> _values = [];
    private readonly FakeHandler _handler = new();
    private IKeyValueService _keyValue;

    public PackageTelemetryJobTests()
    {
        _consent.GetConsentLevel().Returns(UmbracoLevel.Basic);
        _keyValue = InMemoryKeyValue.Create(_values);
    }

    private PackageTelemetryJob Job()
    {
        var monitor = new StaticOptionsMonitor<PackageTelemetryOptions>(_options);
        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns(Environments.Production);
        var siteIdentifier = Substitute.For<ISiteIdentifierService>();
        siteIdentifier.TryGetOrCreateSiteIdentifier(out Arg.Any<Guid>()).Returns(call => { call[0] = Guid.NewGuid(); return true; });
        var umbracoVersion = Substitute.For<IUmbracoVersion>();
        umbracoVersion.SemanticVersion.Returns(new SemVersion(17, 9, 0));

        return new PackageTelemetryJob(
            new TelemetryConsent(_consent, monitor, environment),
            new LastSendStore(_keyValue),
            new TelemetryReportBuilder([new FakeProvider("A", "1.0.0", new TelemetryFeature("a", true, TelemetryLevel.Basic))],
                monitor, siteIdentifier, umbracoVersion, new TestLogger<TelemetryReportBuilder>()),
            new TelemetryClient(new StubHttpClientFactory(_handler), monitor, new TestLogger<TelemetryClient>()),
            monitor,
            _time,
            new TestLogger<PackageTelemetryJob>());
    }

    private LastSend? Stored() => new LastSendStore(InMemoryKeyValue.Create(_values)).Read();

    [Fact]
    public void Runs_daily_on_single_and_publisher_servers_only()
    {
        var job = Job();

        job.Period.Should().Be(TimeSpan.FromHours(24));
        job.ServerRoles.Should().Equal(ServerRole.Single, ServerRole.SchedulingPublisher);
        job.IgnoredDelay.Should().Be(TimeSpan.FromHours(1));
    }

    [Fact]
    public void Members_newer_Umbracos_add_are_virtual_so_their_defaults_do_not_win()
    {
        // Built against 17.0.0, these members are not part of the interface at compile time. On 17.5+
        // and 18.x the interface adds them with defaults, and the runtime uses our members instead of
        // those defaults only if they are virtual.
        var job = typeof(PackageTelemetryJob);

        job.GetProperty(nameof(PackageTelemetryJob.IgnoredDelay))!.GetMethod!.IsVirtual.Should().BeTrue();
        job.GetMethod(nameof(PackageTelemetryJob.RunJobAsync), [typeof(CancellationToken)])!.IsVirtual.Should().BeTrue();
        job.GetEvent(nameof(PackageTelemetryJob.IgnoredDelayChanged))!.AddMethod!.IsVirtual.Should().BeTrue();
        job.GetEvent(nameof(PackageTelemetryJob.IgnoredDelayChanged))!.RemoveMethod!.IsVirtual.Should().BeTrue();
    }

    [Fact]
    public void First_run_is_5_to_60_minutes_after_startup()
    {
        var delays = Enumerable.Range(0, 200).Select(_ => Job().Delay).ToList();

        delays.Should().OnlyContain(d => d >= TimeSpan.FromMinutes(5) && d <= TimeSpan.FromMinutes(60));
        delays.Distinct().Should().HaveCountGreaterThan(1);
    }

    [Fact]
    public void FirstRunDelay_replaces_the_random_delay()
    {
        _options.FirstRunDelay = TimeSpan.FromSeconds(30);

        Job().Delay.Should().Be(TimeSpan.FromSeconds(30));
    }

    [Fact]
    public async Task Sends_and_records_the_attempt()
    {
        await Job().RunJobAsync(CancellationToken.None);

        _handler.Requests.Should().ContainSingle();
        Stored().Should().Be(new LastSend(_time.GetUtcNow(), true, "HTTP 202"));
    }

    [Fact]
    public async Task The_parameterless_run_of_Umbraco_17_sends_too()
    {
        await Job().RunJobAsync();

        _handler.Requests.Should().ContainSingle();
    }

    [Fact]
    public async Task A_second_run_within_23_hours_sends_nothing()
    {
        var job = Job();
        await job.RunJobAsync(CancellationToken.None);
        _time.Advance(TimeSpan.FromHours(23) - TimeSpan.FromMinutes(1));

        await job.RunJobAsync(CancellationToken.None);

        _handler.Requests.Should().ContainSingle();
    }

    [Fact]
    public async Task A_run_after_23_hours_sends_again()
    {
        var job = Job();
        await job.RunJobAsync(CancellationToken.None);
        _time.Advance(TimeSpan.FromHours(23));

        await job.RunJobAsync(CancellationToken.None);

        _handler.Requests.Should().HaveCount(2);
    }

    [Fact]
    public async Task A_failed_attempt_also_waits_a_day()
    {
        _handler.Status = HttpStatusCode.InternalServerError;
        var job = Job();
        await job.RunJobAsync(CancellationToken.None);
        _time.Advance(TimeSpan.FromHours(1));

        await job.RunJobAsync(CancellationToken.None);

        _handler.Requests.Should().ContainSingle();
        Stored()!.Succeeded.Should().BeFalse();
        Stored()!.Outcome.Should().Be("HTTP 500");
    }

    [Fact]
    public async Task A_future_dated_last_send_is_ignored()
    {
        new LastSendStore(_keyValue).Write(new LastSend(_time.GetUtcNow().AddDays(300), true, "HTTP 202"));

        await Job().RunJobAsync(CancellationToken.None);

        _handler.Requests.Should().ContainSingle();
    }

    [Fact]
    public async Task An_unreadable_last_send_is_ignored()
    {
        _values[LastSendStore.Key] = "garbage";

        await Job().RunJobAsync(CancellationToken.None);

        _handler.Requests.Should().ContainSingle();
    }

    [Fact]
    public async Task Blocked_consent_sends_and_records_nothing()
    {
        _consent.GetConsentLevel().Returns(UmbracoLevel.Minimal);

        await Job().RunJobAsync(CancellationToken.None);

        _handler.Requests.Should().BeEmpty();
        _values.Should().BeEmpty();
    }

    [Fact]
    public async Task Shutdown_mid_send_records_nothing_and_does_not_throw()
    {
        _handler.Behaviour = FakeHandler.NeverAnswers;
        using var cts = new CancellationTokenSource();

        var run = Job().RunJobAsync(cts.Token);
        await _handler.Entered.Task;
        cts.Cancel();

        await FluentActions.Awaiting(() => run).Should().NotThrowAsync();
        _values.Should().BeEmpty();
    }

    [Fact]
    public async Task Nothing_escapes_the_job()
    {
        _keyValue = Substitute.For<IKeyValueService>();
        _keyValue.GetValue(Arg.Any<string>()).Returns(_ => throw new InvalidOperationException("the database is down"));

        await FluentActions.Awaiting(() => Job().RunJobAsync(CancellationToken.None)).Should().NotThrowAsync();
    }
}
