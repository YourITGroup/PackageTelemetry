using System.Net;

namespace YourITGroup.PackageTelemetry.Tests.Support;

/// <summary>A receiver: records each request and answers with <see cref="Status"/>, or as <see cref="Behaviour"/> says.</summary>
internal sealed class FakeHandler : HttpMessageHandler
{
    public HttpStatusCode Status { get; set; } = HttpStatusCode.Accepted;

    /// <summary>When set, runs instead of answering with <see cref="Status"/>.</summary>
    public Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>? Behaviour { get; set; }

    public List<(HttpRequestMessage Request, string Body)> Requests { get; } = [];

    /// <summary>Completes when a request arrives.</summary>
    public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
        Requests.Add((request, body));
        Entered.TrySetResult();
        return Behaviour is null ? new HttpResponseMessage(Status) : await Behaviour(request, cancellationToken);
    }

    /// <summary>Waits until the request is cancelled: a receiver that never answers.</summary>
    public static async Task<HttpResponseMessage> NeverAnswers(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.Infinite, cancellationToken);
        throw new InvalidOperationException("unreachable");
    }
}

internal sealed class StubHttpClientFactory(HttpMessageHandler handler, TimeSpan? timeout = null) : IHttpClientFactory
{
    public string? LastName { get; private set; }

    public HttpClient CreateClient(string name)
    {
        LastName = name;
        return new HttpClient(handler, disposeHandler: false) { Timeout = timeout ?? TimeSpan.FromSeconds(10) };
    }
}
