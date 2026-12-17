using System;
using System.Collections.Generic;
using System.Linq;

namespace YourITGroup.PackageTelemetry.Contract
{
    /// <summary>The four kinds of value a feature may have.</summary>
    public enum TelemetryValueKind
    {
        Boolean,
        Number,
        Text,
        List,
    }

    /// <summary>
    /// A feature's value: <c>true</c>/<c>false</c>, a whole number, a string, or a list of strings.
    /// It is stored as given; <see cref="ContractValidation.ValidateValue"/> checks the limits.
    /// </summary>
    public sealed class TelemetryValue : IEquatable<TelemetryValue>
    {
        private readonly bool _boolean;
        private readonly int _number;
        private readonly string? _text;
        private readonly IReadOnlyList<string>? _list;

        private TelemetryValue(TelemetryValueKind kind, bool boolean = false, int number = 0, string? text = null, IReadOnlyList<string>? list = null)
        {
            Kind = kind;
            _boolean = boolean;
            _number = number;
            _text = text;
            _list = list;
        }

        public TelemetryValueKind Kind { get; }

        public static TelemetryValue Of(bool value) => new(TelemetryValueKind.Boolean, boolean: value);

        public static TelemetryValue Of(int value) => new(TelemetryValueKind.Number, number: value);

        public static TelemetryValue Of(string value) => new(TelemetryValueKind.Text, text: value);

        /// <summary>A list value. The items are copied, so later changes to the source don't show.</summary>
        public static TelemetryValue Of(IEnumerable<string> values) =>
            new(TelemetryValueKind.List, list: values?.ToArray());

        public static implicit operator TelemetryValue(bool value) => Of(value);

        public static implicit operator TelemetryValue(int value) => Of(value);

        public static implicit operator TelemetryValue(string value) => Of(value);

        public static implicit operator TelemetryValue(string[] values) => Of(values);

        public bool AsBoolean() => Kind == TelemetryValueKind.Boolean ? _boolean : throw WrongKind(TelemetryValueKind.Boolean);

        public int AsNumber() => Kind == TelemetryValueKind.Number ? _number : throw WrongKind(TelemetryValueKind.Number);

        public string AsText() => Kind == TelemetryValueKind.Text ? _text! : throw WrongKind(TelemetryValueKind.Text);

        public IReadOnlyList<string> AsList() => Kind == TelemetryValueKind.List ? _list! : throw WrongKind(TelemetryValueKind.List);

        public bool Equals(TelemetryValue? other)
        {
            if (other is null || other.Kind != Kind)
            {
                return false;
            }

            return Kind switch
            {
                TelemetryValueKind.Boolean => _boolean == other._boolean,
                TelemetryValueKind.Number => _number == other._number,
                TelemetryValueKind.Text => string.Equals(_text, other._text, StringComparison.Ordinal),
                _ => _list is null ? other._list is null : other._list is not null && _list.SequenceEqual(other._list, StringComparer.Ordinal),
            };
        }

        public override bool Equals(object? obj) => Equals(obj as TelemetryValue);

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = (int)Kind * 397;
                switch (Kind)
                {
                    case TelemetryValueKind.Boolean:
                        return hash ^ (_boolean ? 1 : 0);
                    case TelemetryValueKind.Number:
                        return hash ^ _number;
                    case TelemetryValueKind.Text:
                        return hash ^ (_text is null ? 0 : StringComparer.Ordinal.GetHashCode(_text));
                    default:
                        if (_list is not null)
                        {
                            foreach (var item in _list)
                            {
                                hash = (hash * 31) ^ (item is null ? 0 : StringComparer.Ordinal.GetHashCode(item));
                            }
                        }

                        return hash;
                }
            }
        }

        public override string ToString() => Kind switch
        {
            TelemetryValueKind.Boolean => _boolean ? "true" : "false",
            TelemetryValueKind.Number => _number.ToString(System.Globalization.CultureInfo.InvariantCulture),
            TelemetryValueKind.Text => _text ?? "(null)",
            _ => _list is null ? "(null)" : "[" + string.Join(", ", _list) + "]",
        };

        private InvalidOperationException WrongKind(TelemetryValueKind wanted) =>
            new($"The value is a {Kind}, not a {wanted}.");
    }
}
