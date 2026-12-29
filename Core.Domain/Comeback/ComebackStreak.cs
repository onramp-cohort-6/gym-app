namespace Core.Domain.Comeback;

/// <summary>The points streak definition (ER v4.2), applied to a window of check-in days.</summary>
public static class ComebackStreak
{
    public const int VisitsThatCount = 3;

    /// <summary>
    /// The longest streak in the <paramref name="lookbackDays"/> days up to <paramref name="lastCheckIn"/>. Weeks run Monday to
    /// Sunday: no visit breaks the streak, 1 or 2 keep it, 3 or more add one.
    /// </summary>
    public static int Longest(IReadOnlyCollection<DateOnly> checkInDays, DateOnly lastCheckIn, int lookbackDays)
    {
        var from = lastCheckIn.AddDays(-lookbackDays);
        var visits = checkInDays.Where(d => d >= from && d <= lastCheckIn).GroupBy(WeekStart).ToDictionary(g => g.Key, g => g.Count());

        int longest = 0, current = 0;
        for (var week = WeekStart(from); week <= lastCheckIn; week = week.AddDays(7))
        {
            var count = visits.GetValueOrDefault(week);
            if (count == 0)
                current = 0;
            else if (count >= VisitsThatCount)
                longest = Math.Max(longest, ++current);
        }

        return longest;
    }

    private static DateOnly WeekStart(DateOnly date) => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
}
