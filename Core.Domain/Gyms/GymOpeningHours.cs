using Core.Domain.Common;

namespace Core.Domain.Gyms;

/// <summary>
/// One opening range of the whole gym on one weekday, in gym-local wall-clock time (M1.21-C). Several rows may share a
/// day; a day without a row is closed, and a gym without any row did not give its hours. Separate from space hours.
/// </summary>
public sealed class GymOpeningHours : IGymScoped
{
    public const int MaxRangesPerDay = 3;

    public Guid Id { get; set; }
    public Guid WorkspaceId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly OpensAt { get; set; }

    /// <summary>After <see cref="OpensAt"/>: nothing runs past midnight.</summary>
    public TimeOnly ClosesAt { get; set; }
}
