namespace Core.Application.Common.Validation;

/// <summary>
/// Every date (no time component) in the app is <c>ddMMyyyy</c> — day, month, 4-digit year,
/// no separators — and every date+time is <c>ddMMyyyy HH:mm:ss</c> in UTC (see
/// <c>DateTimeOffsetFormatConverter</c> in Core.Api for the latter, applied globally to JSON
/// serialization). Fields that are genuinely typed as <see cref="DateTimeOffset"/> get that
/// format for free; fields stored as free-text strings (e.g. date of birth) need this pattern
/// enforced explicitly since there's no type system backing them.
/// </summary>
public static class DateFormats
{
    public const string DateOnlyPattern = @"^\d{2}\d{2}\d{4}$";
}
