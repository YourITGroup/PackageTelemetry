namespace YourITGroup.PackageTelemetry.Contract.Tests;

public class ContractValidationTests
{
    [Theory]
    [InlineData("editors.holidays")]
    [InlineData("holidays.ruleKinds")]
    [InlineData("a")]
    [InlineData("a1.B2")]
    public void Accepts_keys_in_the_contract(string key) => ContractValidation.ValidateKey(key).Should().BeNull();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Editors.holidays")]
    [InlineData("1editors")]
    [InlineData("editors..holidays")]
    [InlineData("editors.")]
    [InlineData("editors-holidays")]
    [InlineData("editors.holi days")]
    [InlineData("editors\n")]
    public void Rejects_keys_outside_the_contract(string? key) => ContractValidation.ValidateKey(key).Should().NotBeNull();

    [Fact]
    public void A_64_character_key_is_valid_and_65_is_not()
    {
        ContractValidation.ValidateKey("a" + new string('b', 63)).Should().BeNull();
        ContractValidation.ValidateKey("a" + new string('b', 64)).Should().NotBeNull();
    }

    [Fact]
    public void Numbers_run_from_0_to_1000000()
    {
        ContractValidation.ValidateValue(0).Should().BeNull();
        ContractValidation.ValidateValue(1_000_000).Should().BeNull();
        ContractValidation.ValidateValue(-1).Should().NotBeNull();
        ContractValidation.ValidateValue(1_000_001).Should().Be("number 1000001 is above 1000000");
    }

    [Fact]
    public void Text_is_at_most_100_characters_and_not_null()
    {
        ContractValidation.ValidateValue("").Should().BeNull();
        ContractValidation.ValidateValue(new string('x', 100)).Should().BeNull();
        ContractValidation.ValidateValue(new string('x', 101)).Should().NotBeNull();
        ContractValidation.ValidateValue((TelemetryValue?)null).Should().NotBeNull();
        ContractValidation.ValidateValue(TelemetryValue.Of((string)null!)).Should().NotBeNull();
    }

    [Fact]
    public void A_list_has_at_most_100_items_each_valid_text()
    {
        ContractValidation.ValidateValue(Enumerable.Repeat("AU", 100).ToArray()).Should().BeNull();
        ContractValidation.ValidateValue(Enumerable.Repeat("AU", 101).ToArray()).Should().NotBeNull();
        ContractValidation.ValidateValue(new[] { "AU", new string('x', 101) }).Should().NotBeNull();
        ContractValidation.ValidateValue(TelemetryValue.Of(new string?[] { "AU", null }!)).Should().NotBeNull();
        ContractValidation.ValidateValue(TelemetryValue.Of((IEnumerable<string>)null!)).Should().NotBeNull();
    }
}
