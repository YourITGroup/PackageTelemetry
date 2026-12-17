using Umbraco.Cms.Core.Services;

namespace YourITGroup.PackageTelemetry.Tests.Support;

internal static class InMemoryKeyValue
{
    /// <summary>An <see cref="IKeyValueService"/> backed by <paramref name="store"/>.</summary>
    public static IKeyValueService Create(Dictionary<string, string?> store)
    {
        var service = Substitute.For<IKeyValueService>();
        service.GetValue(Arg.Any<string>()).Returns(call => store.GetValueOrDefault(call.Arg<string>()));
        service.When(s => s.SetValue(Arg.Any<string>(), Arg.Any<string>()))
            .Do(call => store[call.ArgAt<string>(0)] = call.ArgAt<string>(1));
        return service;
    }
}
