using Core.Application.Common;
using Core.Application.Features.Booking.Contracts;
using Core.Domain.Bookings;

namespace Core.Application.Features.Booking;

/// <summary>Checks a space body's hours, copies it onto a space and maps a space to its contract shape.</summary>
internal static class SpaceFields
{
    public const int MaxHoursBlocks = 14;

    public static Error InvalidHours(string message) => Error.Validation("Space.InvalidHours", message);

    public static Error NameTaken => Error.Conflict("Space.NameTaken", "Another space of this gym already has this name.");

    /// <summary>Each block must open before it closes, on a real weekday, with no two blocks of one day overlapping.</summary>
    public static Error? CheckHours(IReadOnlyList<SpaceHoursDto>? hours)
    {
        if (hours is null)
            return InvalidHours("Hours are required (an empty list means no limit).");
        if (hours.Any(h => h is null))
            return InvalidHours("A block of hours is empty.");
        if (hours.Count > MaxHoursBlocks)
            return InvalidHours($"At most {MaxHoursBlocks} blocks of hours.");
        if (hours.Any(h => !Enum.IsDefined(h.DayOfWeek)))
            return InvalidHours("A block has an unknown weekday.");
        if (hours.Any(h => h.ClosesAt <= h.OpensAt))
            return InvalidHours("A block must close after it opens.");

        foreach (var day in hours.GroupBy(h => h.DayOfWeek))
        {
            var blocks = day.OrderBy(h => h.OpensAt).ToList();
            for (var i = 1; i < blocks.Count; i++)
            {
                if (blocks[i].OpensAt < blocks[i - 1].ClosesAt)
                    return InvalidHours($"Two blocks on {day.Key} overlap.");
            }
        }

        return null;
    }

    public static void Apply(Space space, SaveSpaceRequest body)
    {
        space.Name = body.Name.Trim();
        space.ConcurrentSessions = body.ConcurrentSessions;
        space.SlotMinutes = body.SlotMinutes;
        space.IsActive = body.IsActive;
    }

    public static List<SpaceHours> NewHours(Space space, IEnumerable<SpaceHoursDto> hours) =>
        hours.Select(h => new SpaceHours
        {
            Id = Guid.NewGuid(),
            WorkspaceId = space.WorkspaceId,
            SpaceId = space.Id,
            DayOfWeek = h.DayOfWeek,
            OpensAt = h.OpensAt,
            ClosesAt = h.ClosesAt,
        }).ToList();

    public static SpaceDto ToDto(Space space, IEnumerable<SpaceHours> hours) =>
        new(space.Id, space.Name, space.ConcurrentSessions, space.SlotMinutes, space.IsActive,
            hours.OrderBy(h => h.DayOfWeek).ThenBy(h => h.OpensAt).Select(h => new SpaceHoursDto(h.DayOfWeek, h.OpensAt, h.ClosesAt)).ToList());
}
