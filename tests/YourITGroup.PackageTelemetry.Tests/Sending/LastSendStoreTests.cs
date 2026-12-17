using YourITGroup.PackageTelemetry.Sending;
using YourITGroup.PackageTelemetry.Tests.Support;

namespace YourITGroup.PackageTelemetry.Tests.Sending;

public class LastSendStoreTests
{
    private readonly Dictionary<string, string?> _values = [];

    [Fact]
    public void Writes_and_reads_back()
    {
        var store = new LastSendStore(InMemoryKeyValue.Create(_values));
        var sent = new LastSend(new DateTimeOffset(2026, 12, 17, 3, 4, 5, TimeSpan.Zero), false, "HTTP 500");

        store.Write(sent);

        _values.Should().ContainKey("PackageTelemetry.LastSend");
        store.Read().Should().Be(sent);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("\"old\"")]
    [InlineData("garbage")]
    public void Missing_or_unreadable_reads_as_null(string? stored)
    {
        _values[LastSendStore.Key] = stored;

        new LastSendStore(InMemoryKeyValue.Create(_values)).Read().Should().BeNull();
    }
}
