using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Core.Api.Common.Serialization;

/// <summary>
/// Formats every <see cref="DateOnly"/> as <c>ddMMyyyy</c> (e.g. <c>17122026</c>): a gym-local date, the same pattern
/// as <c>User.DateOfBirth</c> (docs/gym/api-contract.md, "Date-only values"). Registered next to
/// <see cref="DateTimeOffsetFormatConverter"/> in Program.cs.
/// </summary>
public sealed class DateOnlyFormatConverter : JsonConverter<DateOnly>
{
    public const string Format = "ddMMyyyy";

    public override DateOnly Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var value = reader.GetString();
        if (DateOnly.TryParseExact(value, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return date;
        }

        throw new JsonException($"Expected a date in the format {Format}.");
    }

    public override void Write(Utf8JsonWriter writer, DateOnly value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString(Format, CultureInfo.InvariantCulture));
}
