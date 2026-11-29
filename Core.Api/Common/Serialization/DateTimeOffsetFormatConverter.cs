using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Core.Api.Common.Serialization;

/// <summary>
/// Formats every <see cref="DateTimeOffset"/> in the API surface as <c>ddMMyyyy HH:mm:ss</c>,
/// always in UTC — the app never stores or emits local/offset time, only UTC. The frontend is
/// responsible for converting to the viewer's local timezone for display.
///
/// Registered once in <c>Program.cs</c> via <c>AddJsonOptions</c>, so every command/query
/// response gets this format for free — no per-DTO formatting needed. Applies to
/// <c>DateTimeOffset?</c> as well; System.Text.Json resolves the nullable converter
/// automatically from this one.
/// </summary>
public sealed class DateTimeOffsetFormatConverter : JsonConverter<DateTimeOffset>
{
    private const string Format = "ddMMyyyy HH:mm:ss";

    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var value = reader.GetString();
        if (string.IsNullOrEmpty(value))
        {
            return default;
        }

        if (DateTimeOffset.TryParseExact(
                value, Format, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var exact))
        {
            return exact;
        }

        // Fall back to standard parsing (e.g. ISO 8601) so older clients/tests aren't broken.
        return DateTimeOffset.Parse(
            value, CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.UtcDateTime.ToString(Format, CultureInfo.InvariantCulture));
}
