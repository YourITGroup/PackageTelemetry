using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace YourITGroup.PackageTelemetry.Contract
{
    /// <summary>
    /// Writes a <see cref="TelemetryValue"/> as the bare JSON value (<c>true</c>, <c>2</c>, <c>"Rules"</c>,
    /// <c>["a"]</c>) and reads only those four shapes, with whole numbers only.
    /// </summary>
    internal sealed class TelemetryValueJsonConverter : JsonConverter<TelemetryValue>
    {
        public override bool HandleNull => true;

        public override TelemetryValue Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.True:
                    return TelemetryValue.Of(true);
                case JsonTokenType.False:
                    return TelemetryValue.Of(false);
                case JsonTokenType.Number:
                    return reader.TryGetInt32(out var number)
                        ? TelemetryValue.Of(number)
                        : throw new JsonException("A feature number must be a whole number.");
                case JsonTokenType.String:
                    return TelemetryValue.Of(reader.GetString()!);
                case JsonTokenType.StartArray:
                    var items = new List<string>();
                    while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
                    {
                        if (reader.TokenType != JsonTokenType.String)
                        {
                            throw new JsonException("A feature list holds strings only.");
                        }

                        items.Add(reader.GetString()!);
                    }

                    return TelemetryValue.Of(items);
                default:
                    throw new JsonException($"A feature value can't be {reader.TokenType}.");
            }
        }

        public override void Write(Utf8JsonWriter writer, TelemetryValue? value, JsonSerializerOptions options)
        {
            if (value is null)
            {
                writer.WriteNullValue();
                return;
            }

            switch (value.Kind)
            {
                case TelemetryValueKind.Boolean:
                    writer.WriteBooleanValue(value.AsBoolean());
                    break;
                case TelemetryValueKind.Number:
                    writer.WriteNumberValue(value.AsNumber());
                    break;
                case TelemetryValueKind.Text:
                    writer.WriteStringValue(value.AsText());
                    break;
                default:
                    writer.WriteStartArray();
                    foreach (var item in value.AsList() ?? Array.Empty<string>())
                    {
                        writer.WriteStringValue(item);
                    }

                    writer.WriteEndArray();
                    break;
            }
        }
    }
}
