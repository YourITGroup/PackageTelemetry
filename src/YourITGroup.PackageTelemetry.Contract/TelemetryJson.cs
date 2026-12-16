using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace YourITGroup.PackageTelemetry.Contract
{
    /// <summary>The report's JSON form, the same at both ends.</summary>
    public static class TelemetryJson
    {
        private static readonly JsonSerializerOptions Compact = CreateOptions(indented: false);
        private static readonly JsonSerializerOptions Indented = CreateOptions(indented: true);

        /// <summary>The report as JSON: compact for sending, indented for reading. Only whitespace differs.</summary>
        public static string Serialize(TelemetryReport report, bool indented = false) =>
            JsonSerializer.Serialize(report, indented ? Indented : Compact);

        /// <summary>Reads a report. Throws <see cref="JsonException"/> on a value outside the contract's four shapes.</summary>
        public static TelemetryReport? Deserialize(string json) => JsonSerializer.Deserialize<TelemetryReport>(json, Compact);

        /// <summary>The size of the compact form in UTF-8 bytes, as sent.</summary>
        public static int ByteCount(TelemetryReport report) => Encoding.UTF8.GetByteCount(Serialize(report));

        private static JsonSerializerOptions CreateOptions(bool indented)
        {
            var options = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                DictionaryKeyPolicy = null,
                WriteIndented = indented,

                // The body is JSON over HTTPS, never embedded in HTML: keep text readable ("C++", "é").
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            };
            options.Converters.Add(new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false));
            options.Converters.Add(new TelemetryValueJsonConverter());
            return options;
        }
    }
}
