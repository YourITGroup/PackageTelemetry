using System.Globalization;
using System.Text.RegularExpressions;

namespace YourITGroup.PackageTelemetry.Contract
{
    /// <summary>Checks keys and values against the contract. Each method returns null when valid, otherwise why not.</summary>
    public static class ContractValidation
    {
        private static readonly Regex KeyRegex = new(ContractLimits.KeyPattern, RegexOptions.CultureInvariant);

        public static string? ValidateKey(string? key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return "the key is empty";
            }

            if (key!.Length > ContractLimits.MaxKeyLength)
            {
                return $"the key is {key.Length} characters, above {ContractLimits.MaxKeyLength}";
            }

            // `$` also matches before a final newline, so the match must cover the whole key.
            var match = KeyRegex.Match(key);
            return match.Success && match.Length == key.Length
                ? null
                : "the key is not lower-case dotted (" + ContractLimits.KeyPattern + ")";
        }

        public static string? ValidateValue(TelemetryValue? value)
        {
            if (value is null)
            {
                return "the value is null";
            }

            switch (value.Kind)
            {
                case TelemetryValueKind.Boolean:
                    return null;
                case TelemetryValueKind.Number:
                    var number = value.AsNumber();
                    if (number < 0)
                    {
                        return $"number {number.ToString(CultureInfo.InvariantCulture)} is below 0";
                    }

                    return number > ContractLimits.MaxNumber
                        ? $"number {number.ToString(CultureInfo.InvariantCulture)} is above {ContractLimits.MaxNumber.ToString(CultureInfo.InvariantCulture)}"
                        : null;
                case TelemetryValueKind.Text:
                    return ValidateText(value.AsText(), "text");
                default:
                    var list = value.AsList();
                    if (list is null)
                    {
                        return "the list is null";
                    }

                    if (list.Count > ContractLimits.MaxListItems)
                    {
                        return $"the list has {list.Count} items, above {ContractLimits.MaxListItems}";
                    }

                    for (var i = 0; i < list.Count; i++)
                    {
                        var reason = ValidateText(list[i], $"list item {i + 1}");
                        if (reason is not null)
                        {
                            return reason;
                        }
                    }

                    return null;
            }
        }

        private static string? ValidateText(string? text, string what)
        {
            if (text is null)
            {
                return what + " is null";
            }

            return text.Length > ContractLimits.MaxTextLength
                ? $"{what} is {text.Length} characters, above {ContractLimits.MaxTextLength}"
                : null;
        }
    }
}
