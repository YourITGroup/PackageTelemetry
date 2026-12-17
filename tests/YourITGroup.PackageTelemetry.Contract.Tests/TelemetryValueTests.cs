namespace YourITGroup.PackageTelemetry.Contract.Tests;

public class TelemetryValueTests
{
    [Fact]
    public void Each_kind_reads_back_and_the_wrong_kind_throws()
    {
        var boolean = TelemetryValue.Of(true);
        boolean.Kind.Should().Be(TelemetryValueKind.Boolean);
        boolean.AsBoolean().Should().BeTrue();
        boolean.Invoking(v => v.AsNumber()).Should().Throw<InvalidOperationException>();

        var number = TelemetryValue.Of(7);
        number.Kind.Should().Be(TelemetryValueKind.Number);
        number.AsNumber().Should().Be(7);
        number.Invoking(v => v.AsText()).Should().Throw<InvalidOperationException>();

        var text = TelemetryValue.Of("Rules");
        text.Kind.Should().Be(TelemetryValueKind.Text);
        text.AsText().Should().Be("Rules");
        text.Invoking(v => v.AsList()).Should().Throw<InvalidOperationException>();

        var list = TelemetryValue.Of(new[] { "a", "b" });
        list.Kind.Should().Be(TelemetryValueKind.List);
        list.AsList().Should().Equal("a", "b");
        list.Invoking(v => v.AsBoolean()).Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Implicit_conversions_pick_the_kind()
    {
        TelemetryValue b = false, n = 3, t = "x", l = new[] { "y" };
        b.Kind.Should().Be(TelemetryValueKind.Boolean);
        n.Kind.Should().Be(TelemetryValueKind.Number);
        t.Kind.Should().Be(TelemetryValueKind.Text);
        l.Kind.Should().Be(TelemetryValueKind.List);
    }

    [Fact]
    public void Equal_values_are_equal()
    {
        TelemetryValue.Of(new[] { "a", "b" }).Should().Be(TelemetryValue.Of(new[] { "a", "b" }));
        TelemetryValue.Of(new[] { "a", "b" }).GetHashCode().Should().Be(TelemetryValue.Of(new[] { "a", "b" }).GetHashCode());
        TelemetryValue.Of(new[] { "a", "b" }).Should().NotBe(TelemetryValue.Of(new[] { "b", "a" }));
        TelemetryValue.Of(1).Should().NotBe(TelemetryValue.Of(true));
        TelemetryValue.Of("1").Should().NotBe(TelemetryValue.Of(1));
        TelemetryValue.Of(5).Should().Be(TelemetryValue.Of(5));
    }

    [Fact]
    public void A_list_is_copied_when_it_is_made()
    {
        var items = new List<string> { "a" };
        var value = TelemetryValue.Of(items);
        items.Add("b");
        value.AsList().Should().Equal("a");
    }
}
