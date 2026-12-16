using System.Net;
using Microsoft.Extensions.Logging;
using YourITGroup.PackageTelemetry.Sending;
using YourITGroup.PackageTelemetry.Tests.Support;

namespace YourITGroup.PackageTelemetry.Tests.Sending;

public class TelemetryClientTests
{
    private static readonly TelemetryReport Report = new(1, Guid.Parse("0403e47e-efe7-4cf2-8e97-148681dafc10"), "17.9.0", "10.0.1",
        TelemetryLevel.Basic, [new PackageReport("A", "1.0.0", new Dictionary<string, TelemetryValue> { ["a"] = "C++ é" })]);

    private readonly FakeHandler _handler = new();
    private readonly PackageTelemetryOptions _options = new() { Endpoint = "https://example.test/report" };
    private readonly TestLogger<TelemetryClient> _logger = new();

    private TelemetryClient Client(TimeSpan? timeout = null) =>
        new(new StubHttpClientFactory(_handler, timeout), new StaticOptionsMonitor<PackageTelemetryOptions>(_options), _logger);

    [Fact]
    public async Task Posts_the_compact_json_to_the_endpoint()
    {
        var factory = new StubHttpClientFactory(_handler);

        await new TelemetryClient(factory, new StaticOptionsMonitor<PackageTelemetryOptions>(_options), _logger)
            .SendAsync(Report, CancellationToken.None);

        factory.LastName.Should().Be(TelemetryClient.HttpClientName);
        var (request, body) = _handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.RequestUri.Should().Be(new Uri("https://example.test/report"));
        request.Content!.Headers.ContentType!.MediaType.Should().Be("application/json");
        body.Should().Be(TelemetryJson.Serialize(Report));
    }

    [Fact]
    public async Task A_202_is_a_success()
    {
        (await Client().SendAsync(Report, CancellationToken.None)).Should().Be(new SendOutcome(true, "HTTP 202"));
    }

    [Fact]
    public async Task A_500_is_a_failure_not_an_exception()
    {
        _handler.Status = HttpStatusCode.InternalServerError;

        (await Client().SendAsync(Report, CancellationToken.None)).Should().Be(new SendOutcome(false, "HTTP 500"));
        _logger.At(LogLevel.Debug).Should().ContainSingle();
        _logger.Entries.Should().OnlyContain(e => e.Level == LogLevel.Debug);
    }

    [Fact]
    public async Task A_network_error_is_a_failure_not_an_exception()
    {
        _handler.Behaviour = (_, _) => throw new HttpRequestException("no route");

        (await Client().SendAsync(Report, CancellationToken.None)).Should().Be(new SendOutcome(false, "Network error"));
        _logger.Entries.Should().OnlyContain(e => e.Level == LogLevel.Debug);
    }

    [Fact]
    public async Task A_slow_receiver_times_out()
    {
        _handler.Behaviour = FakeHandler.NeverAnswers;

        (await Client(TimeSpan.FromMilliseconds(100)).SendAsync(Report, CancellationToken.None))
            .Should().Be(new SendOutcome(false, "Timed out"));
    }

    [Fact]
    public async Task The_callers_cancellation_is_not_swallowed()
    {
        _handler.Behaviour = FakeHandler.NeverAnswers;
        using var cts = new CancellationTokenSource();

        var send = Client().SendAsync(Report, cts.Token);
        await _handler.Entered.Task;
        cts.Cancel();

        await FluentActions.Awaiting(() => send).Should().ThrowAsync<OperationCanceledException>();
    }
}
