using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces;
using Core.Application.Features.Gyms;
using Core.Domain.Common;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Points;

namespace Core.Infrastructure.Persistence.Demo;

/// <summary>How many rows a demo seed run added and how many were already there.</summary>
public sealed record DemoSeedResult(int Created, int AlreadyThere);

/// <summary>
/// The demo world (S0.15B): three Managed gyms with their defaults, four staff per gym, 30, 15 and 10 members, a few
/// pending join requests and two referrals. Safe to run again: every row has a stable id (<see cref="DemoIds"/>) and a
/// row that exists is left exactly as it is, so a second run creates nothing. Choices are random but from a fixed seed,
/// and dates are relative to the day of the first run. Module seeds (check-ins, bookings, memberships) add their own
/// data on top and use <see cref="DemoIds"/> to find these gyms and people. The password is a parameter, never stored.
/// </summary>
public static class DemoDataSeeder
{
    private const string Author = "DemoSeed";

    private static readonly Guid AdminRoleId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    private static readonly string[] EnglishFirst =
        ["Daniel", "Maya", "Karim", "Lina", "Omar", "Sara", "Jad", "Nour", "Ziad", "Rita", "Tony", "Hala", "Marc", "Dina", "Rami", "Yara", "Elie", "Salma", "Fadi", "Joelle"];
    private static readonly string[] EnglishLast =
        ["Haddad", "Khoury", "Nasr", "Saade", "Fares", "Mansour", "Azar", "Gemayel", "Daher", "Matar", "Rahme", "Sleiman", "Chami", "Bitar", "Tabet"];
    private static readonly string[] ArabicFirst =
        ["أحمد", "ليلى", "خالد", "مريم", "يوسف", "هدى", "طارق", "رنا", "سامر", "دانة", "باسل", "ندى", "وسام", "ريم", "هادي"];
    private static readonly string[] ArabicLast =
        ["الحايك", "شمعون", "الخطيب", "عيسى", "نعمة", "الأسمر", "حداد", "زين", "كرم", "الصايغ", "بدران", "منصور"];

    public static async Task<DemoSeedResult> RunAsync(
        CoreDbContext db, ITenantScope tenant, IPasswordHasher hasher, string password, DateTimeOffset now,
        ILogger logger, CancellationToken cancellationToken = default)
    {
        // Gym tables are filtered by the session gym; this job works for all three, and says so.
        using var _ = tenant.Bypass("demo data seed");

        var today = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero);
        var rng = new Random(DemoIds.RandomSeed);
        var hash = hasher.HashPassword(password); // one hash for all demo users: 600k iterations each would take seconds

        var plan = new Plan();

        foreach (var gym in DemoIds.Gyms)
        {
            var gymId = DemoIds.GymId(gym);
            plan.Workspaces.Add(new Workspace
            {
                Id = gymId, Name = gym.Name, DisplayName = gym.DisplayName, Kind = WorkspaceKind.Managed,
                TimeZone = GymDefaults.TimeZone, Currency = "USD", IsActive = true,
                CreatedAt = today, CreatedBy = Author,
            });
            plan.Settings.Add(new GymSettings
            {
                WorkspaceId = gymId, JoinCode = gym.JoinCode, JoinCodeActive = true, CheckInQrToken = JoinCodes.GenerateQrToken(),
                JoinRequiresApproval = gym.RequiresApproval,
                BookingCancelWindowHours = GymSettings.DefaultBookingCancelWindowHours,
                Latitude = 33.8938m + gym.Number * 0.01m, Longitude = 35.5018m + gym.Number * 0.01m,
                Address = $"Demo street {gym.Number}, Beirut", Phone = "+961 70 000 00" + gym.Number,
                Description = "Demo gym. Not a real business.",
            });
            foreach (var (code, points, isEnabled) in GymDefaults.PointRules)
                plan.Rules.Add(new PointRule
                {
                    Id = DemoIds.For($"rule:{gym.Slug}:{code}"), WorkspaceId = gymId, Code = code, Points = points, IsEnabled = isEnabled,
                    CreatedAt = today, CreatedBy = Author,
                });
        }

        Guid User(string email, string? first, string? last, Guid homeGym)
        {
            var id = DemoIds.For($"user:{email}");
            if (plan.Users.All(u => u.Id != id))
                plan.Users.Add(NewUser(id, email, first, last, hash, homeGym, today, rng));
            return id;
        }

        // Staff: one of each role per gym. Iron Forge's four are the demo accounts of the staff roles.
        var staffRoles = new[] { AdminRoleId, GymRoles.ManagerId, GymRoles.CoachId, GymRoles.FrontDeskId };
        var adminOf = new Dictionary<int, Guid>();
        foreach (var gym in DemoIds.Gyms)
        {
            var gymId = DemoIds.GymId(gym);
            for (var r = 0; r < DemoIds.StaffRoles.Length; r++)
            {
                var (first, last) = PickName(gym, rng);
                var userId = User(DemoIds.StaffEmail(gym, DemoIds.StaffRoles[r]), first, last, gymId);
                if (r == 0) adminOf[gym.Number] = userId;
                plan.AddMembership(gymId, userId, staffRoles[r], MembershipStatus.Active, today.AddDays(-120), null, null, memberNumber: null);
            }
        }

        // Members. Member 1 of the second gym is Iron Forge's member 2: one person in two gyms.
        Guid referrer = Guid.Empty;
        foreach (var gym in DemoIds.Gyms)
        {
            var gymId = DemoIds.GymId(gym);
            for (var n = 1; n <= gym.MemberCount; n++)
            {
                var (first, last) = PickName(gym, rng);
                var daysAgo = rng.Next(5, 91);
                var email = gym.Number == 2 && n == 1 ? DemoIds.TwoGymMemberEmail : DemoIds.MemberEmail(gym, n);
                var userId = User(email, first, last, gymId);

                Guid? referredBy = null;
                if (gym.Number == 1)
                {
                    if (n == DemoIds.ReferrerMemberNumber) referrer = userId;
                    if (n == DemoIds.ReferralPaidMemberNumber) { referredBy = referrer; daysAgo = 60; }
                    if (n == DemoIds.ReferralWaitingMemberNumber) { referredBy = referrer; daysAgo = 4; }
                }

                var joined = today.AddDays(-daysAgo);
                plan.AddMembership(gymId, userId, GymRoles.MemberId, MembershipStatus.Active, joined,
                    gym.RequiresApproval ? adminOf[gym.Number] : null, gym.RequiresApproval ? joined : null,
                    memberNumber: $"{char.ToUpperInvariant(gym.Slug[0])}{n:0000}", referredBy);
            }

            // People waiting for staff: not active, no access, no approval yet.
            for (var n = 1; n <= gym.PendingCount; n++)
            {
                var (first, last) = PickName(gym, rng);
                var userId = User(DemoIds.PendingEmail(gym, n), first, last, gymId);
                plan.AddMembership(gymId, userId, GymRoles.MemberId, MembershipStatus.Pending, today.AddDays(-n), null, null, memberNumber: null);
            }
        }

        var created = 0;
        var existing = 0;
        async Task Add<T>(IQueryable<T> query, DbSet<T> set, List<T> wanted, System.Linq.Expressions.Expression<Func<T, Guid>> key) where T : class
        {
            var (added, present) = await AddMissing(query, set, wanted, key, cancellationToken);
            created += added;
            existing += present;
        }
        await Add(db.Users.IgnoreQueryFilters(), db.Users, plan.Users, u => u.Id);
        await Add(db.Workspaces.IgnoreQueryFilters(), db.Workspaces, plan.Workspaces, w => w.Id);
        await Add(db.GymSettings.IgnoreQueryFilters(), db.GymSettings, plan.Settings, s => s.WorkspaceId);
        await Add(db.PointRules.IgnoreQueryFilters(), db.PointRules, plan.Rules, r => r.Id);

        // A person who left and joined again has a new membership id, and only one open membership per person and gym is
        // allowed. So a person who already has a membership row in the gym under ANOTHER id (any status) is left alone:
        // the plan's stable id would add a second one and break the unique index at startup. Half-finished data (the
        // planned row exists, its profile does not) is still completed by the adds below.
        var gymIds = plan.Workspaces.Select(w => w.Id).ToList();
        var userIds = plan.Users.Select(u => u.Id).ToList();
        var held = (await db.WorkspaceMemberships.IgnoreQueryFilters()
                .Where(m => gymIds.Contains(m.WorkspaceId) && userIds.Contains(m.UserId))
                .Select(m => new { m.Id, m.UserId, m.WorkspaceId }).ToListAsync(cancellationToken));
        var heldIds = held.Select(m => m.Id).ToHashSet();
        var heldPairs = held.Select(m => (m.UserId, m.WorkspaceId)).ToHashSet();
        var skipped = plan.Memberships.Where(m => !heldIds.Contains(m.Id) && heldPairs.Contains((m.UserId, m.WorkspaceId))).ToList();
        var skippedIds = skipped.Select(m => m.Id).ToHashSet();
        plan.Memberships.RemoveAll(m => skippedIds.Contains(m.Id));
        plan.Profiles.RemoveAll(p => skippedIds.Contains(p.WorkspaceMembershipId));
        existing += skipped.Count;
        await Add(db.WorkspaceMemberships.IgnoreQueryFilters(), db.WorkspaceMemberships, plan.Memberships, m => m.Id);
        await Add(db.MemberProfiles.IgnoreQueryFilters(), db.MemberProfiles, plan.Profiles, p => p.WorkspaceMembershipId);

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Demo data: {Gyms} gyms, {Users} users in the plan.", plan.Workspaces.Count, plan.Users.Count);
        return new DemoSeedResult(created, existing);
    }

    private static async Task<(int Added, int Present)> AddMissing<T>(
        IQueryable<T> query, DbSet<T> set, List<T> wanted, System.Linq.Expressions.Expression<Func<T, Guid>> key,
        CancellationToken cancellationToken) where T : class
    {
        var keyFn = key.Compile();
        var ids = wanted.Select(keyFn).ToList();
        var present = (await query.Where(BuildContains(key, ids)).Select(key).ToListAsync(cancellationToken)).ToHashSet();
        var missing = wanted.Where(x => !present.Contains(keyFn(x))).ToList();
        set.AddRange(missing);
        return (missing.Count, wanted.Count - missing.Count);
    }

    private static System.Linq.Expressions.Expression<Func<T, bool>> BuildContains<T>(
        System.Linq.Expressions.Expression<Func<T, Guid>> key, List<Guid> ids)
    {
        var contains = typeof(List<Guid>).GetMethod(nameof(List<Guid>.Contains))!;
        var body = System.Linq.Expressions.Expression.Call(System.Linq.Expressions.Expression.Constant(ids), contains, key.Body);
        return System.Linq.Expressions.Expression.Lambda<Func<T, bool>>(body, key.Parameters);
    }

    private static (string First, string Last) PickName(DemoGym gym, Random rng)
    {
        var arabic = gym.Number == 2 || (gym.Number == 3 && rng.Next(2) == 0);
        return arabic
            ? (ArabicFirst[rng.Next(ArabicFirst.Length)], ArabicLast[rng.Next(ArabicLast.Length)])
            : (EnglishFirst[rng.Next(EnglishFirst.Length)], EnglishLast[rng.Next(EnglishLast.Length)]);
    }

    private static User NewUser(Guid id, string email, string? first, string? last, string hash, Guid homeGym, DateTimeOffset today, Random rng)
    {
        var born = new DateTime(rng.Next(1975, 2005), rng.Next(1, 13), rng.Next(1, 28));
        return new User
        {
            Id = id, Email = email, PasswordHash = hash, FirstName = first, LastName = last,
            EmailVerified = true, IsActive = true, IsDeleted = false, LastWorkspaceId = homeGym,
            Gender = rng.Next(2) == 0 ? Gender.Male : Gender.Female,
            DateOfBirth = born.ToString("ddMMyyyy"),
            PasswordChangedAt = today, CreatedAt = today, CreatedBy = Author,
            Mfa = new MfaSettings { UserId = id },
            Notifications = new NotificationSettings { UserId = id },
        };
    }

    private sealed class Plan
    {
        public List<User> Users { get; } = [];
        public List<Workspace> Workspaces { get; } = [];
        public List<GymSettings> Settings { get; } = [];
        public List<PointRule> Rules { get; } = [];
        public List<WorkspaceMembership> Memberships { get; } = [];
        public List<MemberProfile> Profiles { get; } = [];

        public void AddMembership(
            Guid gymId, Guid userId, Guid roleId, MembershipStatus status, DateTimeOffset joinedAt,
            Guid? approvedBy, DateTimeOffset? approvedAt, string? memberNumber, Guid? referredBy = null)
        {
            var id = DemoIds.For($"membership:{gymId}:{userId}");
            Memberships.Add(new WorkspaceMembership
            {
                Id = id, UserId = userId, WorkspaceId = gymId, RoleId = roleId, Status = status,
                IsActive = status == MembershipStatus.Active, JoinedAt = joinedAt,
                ApprovedByUserId = approvedBy, ApprovedAt = approvedAt, ReferredByUserId = referredBy,
                CreatedAt = joinedAt, CreatedBy = Author,
            });
            // Same WorkspaceId as its membership. Staff get no profile (a member's number is for members).
            if (roleId == GymRoles.MemberId)
                Profiles.Add(new MemberProfile { WorkspaceMembershipId = id, WorkspaceId = gymId, MemberNumber = memberNumber });
        }
    }
}
