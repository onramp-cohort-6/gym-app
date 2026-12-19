using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Core.Api.Common.Serialization;

/// <summary>
/// Formats every <see cref="TimeOnly"/> as <c>HH:mm</c>: a gym-local time of day (opening hours, session start,
/// preferred times; docs/gym/api-contract.md, "Times"). Registered next to <see cref="DateTimeOffsetFormatConverter"/>.
/// </summary>
public sealed class TimeOnlyFormatConverter : JsonConverter<TimeOnly>
{
    public const string Format = "HH:mm";

    public override TimeOnly Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var value = reader.GetString();
        if (TimeOnly.TryParseExact(value, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
        {
            return time;
        }

        throw new JsonException($"Expected a time of day in the format {Format}.");
    }

    public override void Write(Utf8JsonWriter writer, TimeOnly value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString(Format, CultureInfo.InvariantCulture));
}
