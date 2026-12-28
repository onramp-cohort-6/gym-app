using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Features.Booking;
using Core.Domain.Bookings;
using Core.Domain.Gyms;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Demo;

/// <summary>
/// Demo booking data for Iron Forge (S0.26): one space, a class and a personal training service, the coach's weekly
/// hours, sessions for the next <see cref="Days"/> days and a few bookings. Runs after <see cref="DemoDataSeeder"/>.
/// <para>
/// Ids come from the gym-local date, so a second run adds nothing and a run on a later day adds only the new days.
/// A row that exists is left as staff left it, and bookings are only added together with a new session. A session that
/// does not fit (in the past, outside the coach's hours, coach or space taken) is skipped.
/// </para>
/// </summary>
public static class DemoBookingSeeder
{
    public const int Days = 14;

    private const string Author = "DemoSeed";

    // Gym-local start times. They do not overlap: there is one coach.
    private static readonly (string Slot, TimeOnly Start, bool IsClass)[] Slots =
    [
        ("pt-morning", new TimeOnly(10, 0), false),
        ("pt-afternoon", new TimeOnly(16, 0), false),
        ("class", new TimeOnly(18, 0), true),
    ];

    public static async Task<DemoSeedResult> RunAsync(
        CoreDbContext db, ITenantScope tenant, DateTimeOffset now, ILogger logger, CancellationToken cancellationToken = default)
    {
        using var _ = tenant.Bypass("demo booking seed");

        var gym = DemoIds.Gyms[0];
        var gymId = DemoIds.GymId(gym);
        Guid UserId(string email) => DemoIds.For($"user:{email}");
        var coachId = UserId(DemoIds.StaffEmail(gym, "coach"));
        var adminId = UserId(DemoIds.StaffEmail(gym, "admin"));

        var workspace = await db.Workspaces.AsNoTracking().SingleOrDefaultAsync(w => w.Id == gymId, cancellationToken);
        var zone = GymTime.ResolveZone(workspace?.TimeZone);
        var coachWorks = await db.WorkspaceMemberships.AnyAsync(
            m => m.WorkspaceId == gymId && m.UserId == coachId && m.RoleId == GymRoles.CoachId && m.Status == MembershipStatus.Active,
            cancellationToken);
        if (!zone.IsSuccess || !coachWorks)
        {
            logger.LogWarning("Demo bookings skipped: the demo gym has no usable time zone or no active demo coach.");
            return new DemoSeedResult(0, 0);
        }

        var timeZone = zone.Value!;
        // Read before anything is added: no demo class yet means this gym's booking data was never seeded.
        var classId = DemoIds.For("service:forge:hiit");
        var firstRun = !await db.Services.AnyAsync(s => s.Id == classId, cancellationToken);
        var created = 0;
        var existing = 0;

        // Space names are unique per gym: a space staff made under the same name is used as it is.
        var spaceId = DemoIds.For("space:forge:studio");
        const string spaceName = "Main Studio";
        var space = await db.Spaces.FirstOrDefaultAsync(
            s => s.WorkspaceId == gymId && (s.Id == spaceId || s.Name == spaceName), cancellationToken);
        if (space is null)
        {
            space = new Space { Id = spaceId, WorkspaceId = gymId, Name = spaceName, ConcurrentSessions = 1, CreatedBy = Author };
            foreach (var day in Enum.GetValues<DayOfWeek>())
                space.Hours.Add(new SpaceHours
                {
                    Id = DemoIds.For($"spacehours:forge:studio:{day}"), WorkspaceId = gymId, SpaceId = spaceId, DayOfWeek = day,
                    OpensAt = new TimeOnly(6, 0), ClosesAt = new TimeOnly(22, 0), CreatedBy = Author,
                });
            db.Spaces.Add(space);
            created++;
        }
        else
        {
            existing++;
        }

        async Task<Service> Service(string key, Service planned)
        {
            var id = DemoIds.For($"service:forge:{key}");
            var found = await db.Services.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
            if (found is not null)
            {
                existing++;
                return found;
            }

            planned.Id = id;
            planned.WorkspaceId = gymId;
            planned.CreatedBy = Author;
            db.Services.Add(planned);
            created++;
            return planned;
        }

        var hiit = await Service("hiit", new Service
        {
            Name = "Evening HIIT", Kind = ServiceKind.Class, Description = "Demo class. Booked at once.",
            DurationMinutes = 60, DefaultCapacity = 12, RequiresCoach = true, RequiresApproval = false,
        });
        var training = await Service("pt", new Service
        {
            Name = "Personal Training", Kind = ServiceKind.Personal, Description = "Demo one-to-one session. Staff approve it.",
            DurationMinutes = 60, DefaultCapacity = 1, RequiresCoach = true, RequiresApproval = true,
        });

        // Hours are added on the first run only, and only to a coach who has none: staff may clear the week on purpose.
        var weekly = await db.CoachAvailability.Where(a => a.WorkspaceId == gymId && a.CoachUserId == coachId)
            .ToListAsync(cancellationToken);
        if (firstRun && weekly.Count == 0)
        {
            foreach (var day in Enum.GetValues<DayOfWeek>())
                weekly.Add(new CoachAvailability
                {
                    Id = DemoIds.For($"availability:forge:coach:{day}"), WorkspaceId = gymId, CoachUserId = coachId, DayOfWeek = day,
                    StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(21, 0), CreatedBy = Author,
                });
            db.CoachAvailability.AddRange(weekly);
            created += weekly.Count;
        }
        else
        {
            existing += weekly.Count;
        }

        var today = GymTime.Today(now, timeZone);
        var timeOff = await db.CoachTimeOff.Where(t => t.WorkspaceId == gymId && t.CoachUserId == coachId && t.EndsAt > now)
            .ToListAsync(cancellationToken);
        var sessions = await db.Sessions.Where(s => s.WorkspaceId == gymId && s.EndsAt > now).ToListAsync(cancellationToken);

        // Ids already taken, whatever their time: staff can move a seeded session to an earlier day that is now over.
        var plannedIds = Enumerable.Range(0, Days)
            .SelectMany(offset => Slots.Select(slot => SessionId(slot.Slot, today.AddDays(offset))))
            .ToList();
        var takenIds = (await db.Sessions.Where(s => plannedIds.Contains(s.Id)).Select(s => s.Id).ToListAsync(cancellationToken))
            .ToHashSet();

        // Members who book: not member 1 (the demo member, who books live) and only while they are still members.
        var bookers = Enumerable.Range(3, 10).Select(n => UserId(DemoIds.MemberEmail(gym, n))).ToList();
        var activeBookers = (await db.WorkspaceMemberships
                .Where(m => m.WorkspaceId == gymId && m.Status == MembershipStatus.Active && bookers.Contains(m.UserId))
                .Select(m => m.UserId).ToListAsync(cancellationToken))
            .ToHashSet();
        bookers.RemoveAll(id => !activeBookers.Contains(id));

        for (var offset = 0; offset < Days; offset++)
        {
            var date = today.AddDays(offset);
            foreach (var (slot, start, isClass) in Slots)
            {
                var service = isClass ? hiit : training;
                var id = SessionId(slot, date);
                if (takenIds.Contains(id))
                {
                    existing++;
                    continue;
                }

                var startsAt = GymTime.ToUtcLenient(date, start, timeZone);
                var endsAt = startsAt.AddMinutes(service.DurationMinutes);
                if (startsAt <= now || !service.IsActive
                    || CoachScheduleRule.Check(startsAt, endsAt, timeZone, weekly, timeOff) != CoachScheduleStatus.Ok)
                    continue;

                var overlapping = sessions
                    .Where(s => s.Status != SessionStatus.Cancelled && s.StartsAt < endsAt && s.EndsAt > startsAt).ToList();
                var room = isClass ? space : null;
                if (overlapping.Any(s => s.CoachUserId == coachId)
                    || room is not null && (!room.IsActive || overlapping.Count(s => s.SpaceId == room.Id) >= room.ConcurrentSessions))
                    continue;

                var session = new Session
                {
                    Id = id, WorkspaceId = gymId, ServiceId = service.Id, CoachUserId = coachId, SpaceId = room?.Id,
                    StartsAt = startsAt, EndsAt = endsAt, Capacity = service.DefaultCapacity, CreatedBy = Author,
                };
                db.Sessions.Add(session);
                sessions.Add(session);
                created++;

                if (bookers.Count == 0)
                    continue;

                void Book(int turn, BookingStatus status, Guid? decidedBy)
                {
                    var member = bookers[(date.DayNumber + turn) % bookers.Count];
                    db.Bookings.Add(new Booking
                    {
                        Id = DemoIds.For($"booking:{id}:{member}"), WorkspaceId = gymId, SessionId = id, MemberUserId = member,
                        Status = status, DecidedByUserId = decidedBy,
                        DecidedAt = status == BookingStatus.Approved ? now : null, CreatedBy = Author,
                    });
                    created++;
                }

                // Three of twelve class places; a request waiting for staff every other morning; a booked afternoon
                // every third day. The rest stays free.
                if (isClass)
                {
                    for (var turn = 0; turn < Math.Min(3, bookers.Count); turn++)
                        Book(turn, BookingStatus.Approved, decidedBy: null);
                }
                else if (slot == "pt-morning" && date.DayNumber % 2 == 0)
                {
                    Book(3, BookingStatus.Requested, decidedBy: null);
                }
                else if (slot == "pt-afternoon" && date.DayNumber % 3 == 0)
                {
                    Book(4, BookingStatus.Approved, decidedBy: adminId);
                }
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Demo bookings: {Created} rows added.", created);
        return new DemoSeedResult(created, existing);
    }

    private static Guid SessionId(string slot, DateOnly date) => DemoIds.For($"session:forge:{slot}:{date:yyyy-MM-dd}");
}
