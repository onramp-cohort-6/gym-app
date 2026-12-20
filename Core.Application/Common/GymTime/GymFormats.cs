using System.Globalization;

namespace Core.Application.Common.GymTime;

/// <summary>
/// The gym-local text formats of the API (docs/gym/api-contract.md, "Times" and "Date-only values"): a date is
/// <c>ddMMyyyy</c>, a time of day is <c>HH:mm</c>. The JSON converters and the query binder in Core.Api use the same
/// patterns; a test keeps the two in step, so there is one spelling of each format.
/// </summary>
public static class GymFormats
{
    /// <summary>A gym-local date, for example <c>17122026</c>.</summary>
    public const string DateFormat = "ddMMyyyy";

    /// <summary>A gym-local time of day, for example <c>07:30</c>.</summary>
    public const string TimeFormat = "HH:mm";

    /// <summary>Formats a date as <c>ddMMyyyy</c>.</summary>
    public static string FormatDate(DateOnly date) => date.ToString(DateFormat, CultureInfo.InvariantCulture);

    /// <summary>Formats a time of day as <c>HH:mm</c> (seconds are dropped).</summary>
    public static string FormatTime(TimeOnly time) => time.ToString(TimeFormat, CultureInfo.InvariantCulture);

    /// <summary>Parses exactly <c>ddMMyyyy</c>; any other shape is false.</summary>
    public static bool TryParseDate(string? value, out DateOnly date) =>
        DateOnly.TryParseExact(value, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    /// <summary>Parses exactly <c>HH:mm</c> (24-hour); any other shape is false.</summary>
    public static bool TryParseTime(string? value, out TimeOnly time)
    {
        // The contract pattern is ^([01]\d|2[0-3]):[0-5]\d$. TimeOnly also reads "24:00" as midnight, so the hour is checked too.
        if (value is { Length: 5 } && int.TryParse(value.AsSpan(0, 2), NumberStyles.None, CultureInfo.InvariantCulture, out var hour) && hour < 24)
        {
            return TimeOnly.TryParseExact(value, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out time);
        }

        time = default;
        return false;
    }
}
