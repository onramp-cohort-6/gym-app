using Core.Application.Common.Interfaces;
using Cronos;
using CronExpressionDescriptor;
using TimeZoneConverter;

namespace Core.Infrastructure.BackgroundJobs;

public sealed class JobCronService : IJobCronService
{
    public JobCronDescriptionResult Describe(string cronExpression, string timeZoneId, DateTimeOffset nowUtc, int take = 5)
    {
        if (string.IsNullOrWhiteSpace(cronExpression))
            return Invalid("Jobs.InvalidCron", "Cron expression is required.");
        if (string.IsNullOrWhiteSpace(timeZoneId))
            return Invalid("Jobs.InvalidTimeZone", "Time zone is required.");

        TimeZoneInfo zone;
        try
        {
            if (timeZoneId != "UTC") TZConvert.IanaToWindows(timeZoneId);
            zone = ResolveTimeZone(timeZoneId);
        }
        catch
        {
            return Invalid("Jobs.InvalidTimeZone", "Invalid time zone.");
        }

        Cronos.CronExpression cron;
        try
        {
            cron = ParseCron(cronExpression);
        }
        catch
        {
            return Invalid("Jobs.InvalidCron", "Invalid cron expression.");
        }

        var occurrences = new List<DateTimeOffset>(take);
        var cursor = nowUtc;
        for (var i = 0; i < take; i++)
        {
            var next = cron.GetNextOccurrence(cursor, zone, false);
            if (next is null) break;
            var nextUtc = next.Value.ToUniversalTime();
            occurrences.Add(nextUtc);
            cursor = nextUtc;
        }

        if (occurrences.Count >= 2 && (occurrences[1] - occurrences[0]) < TimeSpan.FromSeconds(60))
            return Invalid("Jobs.CronTooFrequent", "Cron interval must be at least 60 seconds.");

        string description;
        try
        {
            description = ExpressionDescriptor.GetDescription(cronExpression, new CronExpressionDescriptor.Options
            {
                Use24HourTimeFormat = false,
                Locale = "en"
            });
            description = ClarifyEveryDay(description, cronExpression);
        }
        catch
        {
            description = "Schedule description unavailable.";
        }

        return new JobCronDescriptionResult(true, description, occurrences, null, null);
    }

    /// <summary>
    /// CronExpressionDescriptor renders an unrestricted-day, fixed-time cron (e.g. "0 1 * * *") as
    /// just "At 01:00 AM" — correct, but easy to misread as "once" rather than "daily". When both
    /// the day-of-month and day-of-week fields are unrestricted ("*"), rewrite that leading "At " to
    /// "Every day at " so the recurrence is explicit. Every other shape — a day-of-week restriction
    /// ("At 09:00 AM, Monday through Friday"), an interval ("Every hour"), or a range ("Every 10
    /// minutes, between 06:00 AM and 06:59 PM, ...") — already reads as a real recurrence and is left
    /// untouched; the "At " prefix only ever appears on the single-fixed-time shape this targets.
    /// </summary>
    private static string ClarifyEveryDay(string description, string cronExpression)
    {
        if (!description.StartsWith("At ", StringComparison.Ordinal))
            return description;

        var fields = cronExpression.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var (dayOfMonthIndex, dayOfWeekIndex) = fields.Length switch
        {
            5 => (2, 4),
            6 => (3, 5),
            _ => (-1, -1)
        };
        if (dayOfMonthIndex < 0) return description;

        var everyDay = fields[dayOfMonthIndex] == "*" && fields[dayOfWeekIndex] == "*";
        return everyDay ? "Every day at " + description[3..] : description;
    }

    public static TimeZoneInfo ResolveTimeZone(string timeZoneId)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            return TZConvert.GetTimeZoneInfo(timeZoneId);
        }
    }

    public static Cronos.CronExpression ParseCron(string cronExpression)
    {
        var fields = cronExpression.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var format = fields.Length switch
        {
            5 => CronFormat.Standard,
            6 => CronFormat.IncludeSeconds,
            _ => throw new FormatException("Cron must have 5 or 6 fields.")
        };
        return Cronos.CronExpression.Parse(cronExpression, format);
    }

    private static JobCronDescriptionResult Invalid(string code, string message) =>
        new(false, null, [], code, message);
}
