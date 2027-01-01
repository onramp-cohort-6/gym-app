using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Domain.Challenges;
using Core.Domain.CheckIns;
using Core.Domain.Identity;
using Core.Domain.Notifications;
using Core.Domain.Points;
using Core.Domain.Shop;
using static Core.Infrastructure.Persistence.Demo.DemoSeedBSupport;

namespace Core.Infrastructure.Persistence.Demo;

/// <summary>
/// Demo seed B, the members' side (#237), for Iron Forge only. Runs after <see cref="DemoSeedBSeeder"/> and adds:
/// up to 97 days of accepted check-ins (60 days or more for everyone), 8 lapsed members (23 to 30), a few refused attempts and
/// staff corrections; the points ledger and each member's stored summary built from them by the same rules the live handlers use
/// (check-in points, the 4th and 5th visit of a week, the comeback bonus, a double-points weekend); the weekly streaks; one
/// finished challenge with its bonuses; every one of the eight badges earned by someone; the shop (4 categories, 12 products,
/// reservations in all four states, paid with points or at the counter); and a few notifications for every member.
/// <para>
/// Every row has a stable id (<see cref="DemoIds.For"/>) and visits are chosen by the date, not by a counter, so a second run on the
/// same day adds nothing and a later run adds only the new days. Members 23 to 30 stay away: their last visits were before the
/// comeback campaign of #218, which already stored its own check-ins; a date a member already has is never written twice.
/// A block whose prerequisites are missing is skipped, never half written.
/// </para>
/// </summary>
public static class DemoSeedBMembersSeeder
{
    public const int FirstLapsedMember = 23;
    public const int LastLapsedMember = 30;

    /// <summary>How far back the check-in history goes (never before the member joined).</summary>
    public const int HistoryDays = 97;

    /// <summary>The member whose weekly visits never stop: they earn the Iron Habit badge when the history is long enough.</summary>
    public const int VeteranMember = 3;

    private static readonly Guid ChallengeId = DemoIds.For("challenge:forge:seedb:28-day");

    public static async Task<DemoSeedResult> RunAsync(
        CoreDbContext db, ITenantScope tenant, DateTimeOffset now, ILogger logger, CancellationToken cancellationToken = default)
    {
        using var _ = tenant.Bypass("demo seed B members");

        var gym = DemoIds.Gyms[0];
        var gymId = DemoIds.GymId(gym);
        Guid UserId(string email) => DemoIds.For($"user:{email}");
        var adminId = UserId(DemoIds.StaffEmail(gym, "admin"));
        var managerId = UserId(DemoIds.StaffEmail(gym, "manager"));
        var coachId = UserId(DemoIds.StaffEmail(gym, "coach"));
        var frontId = UserId(DemoIds.StaffEmail(gym, "frontdesk"));

        var workspace = await db.Workspaces.AsNoTracking().SingleOrDefaultAsync(w => w.Id == gymId, cancellationToken);
        var zone = GymTime.ResolveZone(workspace?.TimeZone);
        var wanted = Enumerable.Range(1, gym.MemberCount).ToDictionary(n => n, n => UserId(DemoIds.MemberEmail(gym, n)));
        var numberOf = wanted.ToDictionary(p => p.Value, p => p.Key);
        var memberships = await db.WorkspaceMemberships.IgnoreQueryFilters()
            .Where(m => m.WorkspaceId == gymId && m.Status == MembershipStatus.Active && wanted.Values.Contains(m.UserId))
            .Select(m => new { m.UserId, m.JoinedAt, m.ApprovedAt, m.ReferredByUserId }).ToListAsync(cancellationToken);
        var staffActive = await db.WorkspaceMemberships.IgnoreQueryFilters().CountAsync(
            m => m.WorkspaceId == gymId && m.Status == MembershipStatus.Active
                && (m.UserId == adminId || m.UserId == managerId || m.UserId == coachId || m.UserId == frontId), cancellationToken);
        var rules = await db.PointRules.IgnoreQueryFilters().Where(r => r.WorkspaceId == gymId).ToListAsync(cancellationToken);
        var settings = await db.GymSettings.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.WorkspaceId == gymId, cancellationToken);
        if (!zone.IsSuccess || staffActive < 4 || memberships.Count < 25 || rules.Count < 9 || settings is null)
        {
            logger.LogWarning("Demo seed B (members) skipped: the demo gym needs its time zone, settings, point rules, four staff and 25 active members.");
            return new DemoSeedResult(0, 0);
        }

        var timeZone = zone.Value!;
        var joinedAt = memberships.ToDictionary(m => m.UserId, m => m.JoinedAt);
        var activeIds = joinedAt.Keys.ToHashSet();
        Guid M(int n) => wanted[n];
        var today = GymTime.Today(now, timeZone);
        var lastWeekStart = GymTime.StartOfWeek(today).AddDays(-7);

        // The history windows (lapsed members, the two long breaks, the finished challenge) hang on one date that must not move
        // between runs: the day the challenge was first stored, or today on the very first run. Starting the app on a later day
        // then only adds new days and never rewrites finished history.
        var storedChallenge = await db.Challenges.IgnoreQueryFilters().AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == ChallengeId, cancellationToken);
        var anchor = storedChallenge is null ? today : GymTime.ToLocal(storedChallenge.StartsAt, timeZone).Date.AddDays(49);

        var created = 0;
        var existing = 0;
        async Task Add<T>(IEnumerable<T> rows) where T : Core.Domain.Common.Entity
        {
            var (c, e) = await AddMissingAsync(db, rows, cancellationToken);
            created += c;
            existing += e;
        }

        int? RulePoints(string code)
            => rules.FirstOrDefault(r => r.Code == code && r.IsEnabled && r.Points > 0)?.Points;
        Guid? RuleId(string code) => rules.FirstOrDefault(r => r.Code == code)?.Id;

        // ---- 1. Check-ins ------------------------------------------------------------------------------------------
        var existingCheckIns = await db.CheckIns.IgnoreQueryFilters()
            .Where(c => c.WorkspaceId == gymId && wanted.Values.Contains(c.UserId)).ToListAsync(cancellationToken);
        var storedIds = existingCheckIns.Select(c => c.Id).ToHashSet();
        var taken = existingCheckIns.Where(c => c.Status == CheckInStatus.Accepted).Select(c => (c.UserId, c.LocalDate)).ToHashSet();
        var accepted = existingCheckIns.Where(c => c.Status == CheckInStatus.Accepted).ToList();
        var newCheckIns = new List<CheckIn>();

        DateTimeOffset VisitTime(int n, DateOnly date)
            => GymTime.ToUtcLenient(date, new TimeOnly(6 + (int)(Hash($"hour:{n}:{date:yyyyMMdd}") % 15), (int)(Hash($"minute:{n}:{date:yyyyMMdd}") % 60)), timeZone);

        bool Allowed(int n, DateOnly date)
        {
            if (n == DemoIds.ReferralWaitingMemberNumber)
                return false; // joined a few days ago and has not checked in yet
            if (n is >= FirstLapsedMember and <= LastLapsedMember)
                return date <= anchor.AddDays(-46); // away since the comeback campaign
            if (n is 9 or 10)
                return date <= anchor.AddDays(-54) || date >= anchor.AddDays(-12); // a long break, then back
            if (n is 1 or 2)
                return date < today; // the two demo accounts keep today free to check in live
            return date < today || Hash($"today:{n}:{date:yyyyMMdd}") % 2 == 0;
        }

        int VisitsInWeek(int n, DateOnly weekStart)
        {
            if (n == VeteranMember)
                return 4;
            var visits = 2 + n % 4;
            return visits == 2 && Hash($"bump:{n}:{weekStart:yyyyMMdd}") % 3 == 0 ? 3 : visits;
        }

        foreach (var (n, userId) in wanted.Where(p => activeIds.Contains(p.Value)))
        {
            var joined = GymTime.Today(joinedAt[userId], timeZone);
            var start = joined > today.AddDays(-HistoryDays) ? joined : today.AddDays(-HistoryDays);
            for (var week = GymTime.StartOfWeek(start); week <= today; week = week.AddDays(7))
            {
                var days = Enumerable.Range(0, 7).Select(i => week.AddDays(i))
                    .OrderBy(d => Hash($"visit:{n}:{d:yyyyMMdd}")).Take(VisitsInWeek(n, week)).OrderBy(d => d);
                foreach (var date in days.Where(d => d >= start && d <= today && Allowed(n, d)))
                {
                    var at = VisitTime(n, date);
                    if (at > now || taken.Contains((userId, date)))
                        continue;
                    var checkIn = new CheckIn
                    {
                        Id = DemoIds.For($"checkin:forge:{userId}:{date:yyyyMMdd}"), WorkspaceId = gymId, UserId = userId, LocalDate = date,
                        CheckedInAt = at, Status = CheckInStatus.Accepted, Method = CheckInMethod.Qr,
                        DistanceMeters = 5 + (int)(Hash($"distance:{n}:{date:yyyyMMdd}") % 80), CreatedBy = Author,
                    };
                    newCheckIns.Add(checkIn);
                    accepted.Add(checkIn);
                    taken.Add((userId, date));
                }
            }
        }

        // Three staff corrections: a day the member forgot to scan, entered by the front desk with a reason.
        foreach (var n in new[] { 14, 15, 16 })
        {
            var userId = M(n);
            var id = DemoIds.For($"checkin:forge:correction:{n}");
            if (!activeIds.Contains(userId) || storedIds.Contains(id))
                continue;
            var date = Enumerable.Range(3, 25).Select(i => today.AddDays(-i)).FirstOrDefault(d => !taken.Contains((userId, d)) && d >= GymTime.Today(joinedAt[userId], timeZone));
            if (date == default)
                continue;
            var correction = new CheckIn
            {
                Id = id, WorkspaceId = gymId, UserId = userId, LocalDate = date, CheckedInAt = VisitTime(n, date), Status = CheckInStatus.Accepted,
                Method = CheckInMethod.StaffCorrection, CorrectedByUserId = frontId,
                CorrectionReason = "Member forgot to scan at the door.", CreatedBy = Author,
            };
            newCheckIns.Add(correction);
            accepted.Add(correction);
            taken.Add((userId, date));
        }

        // A few refused attempts, kept as history (they never earn points).
        var refused = new (int Member, int DaysAgo, CheckInRefusalReason Reason, int? Distance)[]
        {
            (4, 2, CheckInRefusalReason.TooFar, 640), (8, 5, CheckInRefusalReason.LocationDenied, null),
            (12, 9, CheckInRefusalReason.QrInvalid, null), (19, 3, CheckInRefusalReason.TooFar, 1250),
            (21, 14, CheckInRefusalReason.LocationDenied, null), (17, 6, CheckInRefusalReason.QrInvalid, null),
        };
        foreach (var r in refused.Where(r => activeIds.Contains(M(r.Member))))
        {
            var date = today.AddDays(-r.DaysAgo);
            newCheckIns.Add(new CheckIn
            {
                Id = DemoIds.For($"checkin:forge:refused:{r.Member}:{r.DaysAgo}"), WorkspaceId = gymId, UserId = M(r.Member), LocalDate = date,
                CheckedInAt = VisitTime(r.Member, date), Status = CheckInStatus.Refused, RefusalReason = r.Reason, Method = CheckInMethod.Qr,
                DistanceMeters = r.Distance, CreatedBy = Author,
            });
        }

        await Add(newCheckIns);

        // ---- 2. The points ledger, by the live rules --------------------------------------------------------------
        var doubleStart = GymTime.StartOfWeek(today.AddDays(-21)).AddDays(-2); // the Saturday before that Monday
        var window = new DoublePointsWindow
        {
            Id = DemoIds.For("doublewindow:forge:weekend"), WorkspaceId = gymId, Name = "Double points weekend",
            StartsAt = GymTime.LocalDayRangeUtc(doubleStart, timeZone).StartUtc,
            EndsAt = GymTime.LocalDayRangeUtc(doubleStart.AddDays(1), timeZone).EndUtc, Multiplier = 2, CreatedBy = Author,
        };
        await Add(new[] { window });

        var userIds0 = wanted.Values.ToList();
        var ledger = new List<PointTransaction>();
        PointTransaction Tx(string key, Guid user, int points, PointReason reason, DateTimeOffset at, string? ruleCode = null,
            string? sourceType = null, Guid? sourceId = null, string? note = null, int? original = null, decimal? multiplier = null,
            Guid? awardedBy = null)
        {
            var row = new PointTransaction
            {
                Id = DemoIds.For($"pointtx:{key}"), WorkspaceId = gymId, UserId = user, Points = points, OriginalPoints = original,
                Multiplier = multiplier, Reason = reason, Note = note, RuleId = ruleCode is null ? null : RuleId(ruleCode),
                SourceType = sourceType, SourceId = sourceId, AwardedByUserId = awardedBy, IdempotencyKey = key, OccurredAt = at,
                CreatedBy = Author,
            };
            ledger.Add(row);
            return row;
        }

        var visitBonus = new Dictionary<int, string>
        {
            [4] = PointRuleCodes.Streak4, [5] = PointRuleCodes.Streak5, [6] = PointRuleCodes.Visit6, [7] = PointRuleCodes.Visit7,
        };
        var checkInPoints = RulePoints(PointRuleCodes.CheckIn);
        var byUser = accepted.GroupBy(c => c.UserId).ToDictionary(g => g.Key, g => g.OrderBy(c => c.LocalDate).ToList());
        foreach (var (user, rows) in byUser)
        {
            DateOnly? previous = null;
            foreach (var c in rows)
            {
                var doubled = c.CheckedInAt >= window.StartsAt && c.CheckedInAt < window.EndsAt;
                if (checkInPoints is { } basePoints)
                    Tx($"checkin:{c.Id}", user, doubled ? basePoints * window.Multiplier : basePoints, PointReason.Rule, c.CheckedInAt,
                        PointRuleCodes.CheckIn, "CheckIn", c.Id, c.Method == CheckInMethod.StaffCorrection ? "Check-in correction" : null,
                        multiplier: doubled ? window.Multiplier : null);

                var (weekStart, weekEnd) = GymTime.WeekRange(c.LocalDate);
                var visitNumber = rows.Count(x => x.LocalDate >= weekStart && x.LocalDate <= c.LocalDate);
                if (visitBonus.TryGetValue(visitNumber, out var bonusCode) && RulePoints(bonusCode) is { } bonus)
                    Tx($"visit:{gymId}:{user}:{weekStart:yyyyMMdd}:{visitNumber}", user, bonus, PointReason.Rule, c.CheckedInAt, bonusCode, "CheckIn", c.Id);

                if (previous is { } last && last <= c.LocalDate.AddDays(-14) && RulePoints(PointRuleCodes.Comeback14) is { } comeback)
                    Tx($"comeback:{c.Id}", user, comeback, PointReason.Rule, c.CheckedInAt, PointRuleCodes.Comeback14, "CheckIn", c.Id);
                previous = c.LocalDate;
            }
        }

        // ---- 3. Weekly streaks (what the weekly job would have counted) -------------------------------------------
        var streaks = new Dictionary<Guid, (int Streak, int Best, DateOnly? Counted, DateOnly? FourthWeekEnd, DateOnly? TwelfthWeekEnd)>();
        foreach (var (user, rows) in byUser)
        {
            var (streak, best) = (0, 0);
            DateOnly? fourth = null, twelfth = null;
            for (var week = GymTime.StartOfWeek(rows[0].LocalDate); week <= lastWeekStart; week = week.AddDays(7))
            {
                var visits = rows.Count(x => x.LocalDate >= week && x.LocalDate <= week.AddDays(6));
                (streak, best) = StreakRules.Apply(streak, best, visits);
                if (streak >= BadgeRules.RegularWeeks)
                    fourth ??= week.AddDays(6);
                if (streak >= BadgeRules.IronHabitWeeks)
                    twelfth ??= week.AddDays(6);
            }

            streaks[user] = (streak, best, GymTime.StartOfWeek(rows[0].LocalDate) <= lastWeekStart ? lastWeekStart : null, fourth, twelfth);
        }

        // ---- 4. One finished challenge, its bonuses and the badges it earns ---------------------------------------
        var challengeStart = anchor.AddDays(-49);
        var challengeEnd = anchor.AddDays(-21);
        var challengeFrom = GymTime.LocalDayRangeUtc(challengeStart, timeZone).StartUtc;
        var challengeTo = GymTime.LocalDayRangeUtc(challengeEnd, timeZone).EndUtc;
        var scores = byUser.Where(p => activeIds.Contains(p.Key) && joinedAt[p.Key] <= challengeTo.AddDays(-7))
            .Select(p => (User: p.Key, Score: p.Value.Count(c => c.LocalDate >= challengeStart && c.LocalDate <= challengeEnd)))
            .Where(s => s.Score > 0)
            .OrderByDescending(s => s.Score).ThenBy(s => s.User.ToString()).ToList();
        var challenge = new Challenge
        {
            Id = ChallengeId, WorkspaceId = gymId, Title = "28-day check-in challenge",
            Description = "Check in as often as you can in four weeks. The top three win bonus points and the Podium badge.",
            Metric = ChallengeMetric.CheckIns, StartsAt = challengeFrom, EndsAt = challengeTo, Status = ChallengeStatus.Ended,
            CreatedByUserId = adminId, CreatedBy = Author,
        };
        var podiumBadge = PointsCatalog.Badges.Single(b => b.Code == "Podium");
        var rewards = new[] { 300, 200, 100 }.Select((bonus, i) => new ChallengeReward
        {
            Id = DemoIds.For($"challengereward:forge:seedb:{i + 1}"), WorkspaceId = gymId, ChallengeId = ChallengeId, Rank = i + 1,
            BonusPoints = bonus, BadgeId = podiumBadge.Id, CreatedBy = Author,
        }).ToList();
        var participants = storedChallenge is not null
            ? await db.ChallengeParticipants.IgnoreQueryFilters().AsNoTracking()
                .Where(p => p.ChallengeId == ChallengeId).OrderBy(p => p.FinalRank).ToListAsync(cancellationToken)
            : scores.Select((s, i) => new ChallengeParticipant
        {
            Id = DemoIds.For($"challengeparticipant:forge:seedb:{s.User}"), WorkspaceId = gymId, ChallengeId = ChallengeId, UserId = s.User,
            JoinedAt = challengeFrom > joinedAt[s.User] ? challengeFrom : joinedAt[s.User], Score = s.Score, FinalRank = i + 1,
            RewardTransactionId = i < 3 ? DemoIds.For($"pointtx:challenge:{ChallengeId}:{s.User}") : null, CreatedBy = Author,
        }).ToList();
        if (storedChallenge is null && participants.Count >= 3)
        {
            foreach (var p in participants.Take(3))
                Tx($"challenge:{ChallengeId}:{p.UserId}", p.UserId, rewards[p.FinalRank!.Value - 1].BonusPoints, PointReason.ChallengeBonus,
                    challengeTo, null, "Challenge", ChallengeId, $"Rank {p.FinalRank} in the 28-day check-in challenge");
            await Add(new[] { challenge });
            await Add(rewards);
            await Add(participants);
        }

        // ---- 5. The shop -------------------------------------------------------------------------------------------
        var categories = new[] { "Shakes", "Snacks", "Supplements", "Merchandise" }
            .Select((name, i) => new ShopCategory
            {
                Id = DemoIds.For($"shopcategory:forge:{name.ToLowerInvariant()}"), WorkspaceId = gymId, Name = name, SortOrder = i + 1, CreatedBy = Author,
            }).ToDictionary(c => c.Name);

        // key, category, name, description, price, points price, stock (null = not tracked), max per reservation
        var catalog = new (string Key, string Category, string Name, string Description, decimal Price, int? Points, int? Stock, int Max)[]
        {
            ("whey-shake", "Shakes", "Whey protein shake", "30 g whey, milk and a banana, mixed at the bar.", 4.50m, 450, 40, 3),
            ("oat-shake", "Shakes", "Banana oat shake", "Oats, banana and peanut butter.", 5.00m, 500, 25, 3),
            ("green-smoothie", "Shakes", "Green recovery smoothie", "Spinach, apple, ginger and lemon.", 5.50m, null, 15, 2),
            ("protein-bar", "Snacks", "Protein bar", "20 g protein, no added sugar.", 2.50m, 250, 60, 5),
            ("energy-balls", "Snacks", "Energy balls", "Dates, almonds and cocoa, a box of four.", 3.00m, 300, 30, 3),
            ("yogurt-cup", "Snacks", "Greek yogurt cup", "High protein yogurt with honey.", 2.00m, null, null, 4),
            ("whey-1kg", "Supplements", "Whey protein 1 kg", "Chocolate whey isolate, 33 servings.", 38.00m, 3800, 12, 1),
            ("creatine", "Supplements", "Creatine monohydrate 300 g", "Unflavoured, 60 servings.", 24.00m, 2400, 8, 1),
            ("bcaa", "Supplements", "BCAA powder", "Watermelon, 30 servings. Sold out.", 29.00m, null, 0, 1),
            ("tshirt", "Merchandise", "Iron Forge T-shirt", "Black cotton, club logo on the chest.", 15.00m, 1500, 20, 2),
            ("towel", "Merchandise", "Gym towel", "Quick-dry microfibre towel.", 8.00m, 800, 35, 3),
            ("bottle", "Merchandise", "Water bottle 1 L", "Steel bottle that keeps drinks cold for 24 hours.", 10.00m, 1000, 18, 2),
        };
        ShopItem NewItem(int i, (string Key, string Category, string Name, string Description, decimal Price, int? Points, int? Stock, int Max) c) => new()
        {
            Id = DemoIds.For($"shopitem:forge:{c.Key}"), WorkspaceId = gymId, CategoryId = categories[c.Category].Id, Name = c.Name,
            Description = c.Description, Price = c.Price, PointsPrice = c.Points, TrackStock = c.Stock is not null,
            StockQuantity = c.Stock, MaxPerReservation = c.Max, MemberMayCancel = i % 2 == 0, CreatedBy = Author,
        };
        var items = catalog.Select((c, i) => NewItem(i, c)).ToDictionary(i => i.Id);
        var itemByKey = catalog.ToDictionary(c => c.Key, c => items[DemoIds.For($"shopitem:forge:{c.Key}")]);
        var storedItems = (await db.ShopItems.IgnoreQueryFilters().Where(i => i.WorkspaceId == gymId).Select(i => i.Id).ToListAsync(cancellationToken)).ToHashSet();
        var newItemIds = items.Keys.Where(id => !storedItems.Contains(id)).ToHashSet();

        // member, product, quantity, pay with, status, days ago, hours ago on top of the days
        var plan = new (int Member, string Item, int Qty, ShopPayWith Pay, ShopReservationStatus Status, int DaysAgo, int HoursAgo)[]
        {
            (1, "protein-bar", 2, ShopPayWith.Counter, ShopReservationStatus.Collected, 4, 0),
            (2, "towel", 1, ShopPayWith.Counter, ShopReservationStatus.Reserved, 0, 3),
            (3, "protein-bar", 2, ShopPayWith.Counter, ShopReservationStatus.Collected, 12, 0),
            (4, "whey-shake", 1, ShopPayWith.Points, ShopReservationStatus.Collected, 9, 0),
            (7, "tshirt", 1, ShopPayWith.Points, ShopReservationStatus.Reserved, 1, 2),
            (8, "towel", 1, ShopPayWith.Counter, ShopReservationStatus.Reserved, 0, 5),
            (11, "creatine", 1, ShopPayWith.Counter, ShopReservationStatus.Cancelled, 8, 0),
            (12, "bottle", 1, ShopPayWith.Points, ShopReservationStatus.Cancelled, 6, 0),
            (13, "protein-bar", 3, ShopPayWith.Counter, ShopReservationStatus.Expired, 6, 0),
            (14, "oat-shake", 1, ShopPayWith.Points, ShopReservationStatus.Expired, 7, 0),
            (15, "whey-1kg", 1, ShopPayWith.Counter, ShopReservationStatus.Reserved, 0, 8),
            (16, "energy-balls", 2, ShopPayWith.Points, ShopReservationStatus.Collected, 5, 0),
            (17, "tshirt", 1, ShopPayWith.Counter, ShopReservationStatus.Collected, 3, 0),
            (18, "whey-shake", 2, ShopPayWith.Points, ShopReservationStatus.Reserved, 0, 2),
            (19, "towel", 1, ShopPayWith.Points, ShopReservationStatus.Collected, 10, 0),
            (20, "yogurt-cup", 1, ShopPayWith.Counter, ShopReservationStatus.Reserved, 0, 1),
        };

        var storedReservations = (await db.ShopReservations.IgnoreQueryFilters().Where(r => r.WorkspaceId == gymId)
            .Select(r => new { r.Id, r.ReservationNumber }).ToListAsync(cancellationToken));
        var storedReservationIds = storedReservations.Select(r => r.Id).ToHashSet();
        var nextNumber = Math.Max(settings.NextReservationNumber, (storedReservations.Count == 0 ? 0 : storedReservations.Max(r => r.ReservationNumber)) + 1);
        var reservations = new List<ShopReservation>();
        var reservationNotices = new List<(Notification, UserNotification)>();
        var soldByItem = new Dictionary<Guid, int>();

        foreach (var p in plan.OrderByDescending(p => p.DaysAgo * 24 + p.HoursAgo))
        {
            var user = M(p.Member);
            var item = itemByKey[p.Item];
            var id = DemoIds.For($"shopreservation:forge:seedb:{p.Member}:{p.Item}:{p.Status}");
            if (!activeIds.Contains(user) || storedReservationIds.Contains(id) || !newItemIds.Contains(item.Id))
                continue;

            var reservedAt = now.AddDays(-p.DaysAgo).AddHours(-p.HoursAgo);
            var pay = p.Pay;
            var cost = (item.PointsPrice ?? 0) * p.Qty;
            if (pay == ShopPayWith.Points)
            {
                var balance = ledger.Where(t => t.UserId == user && t.OccurredAt <= reservedAt).Sum(t => t.Points);
                if (item.PointsPrice is null || cost > balance)
                    pay = ShopPayWith.Counter; // the member could not have paid with points then
            }

            var spend = pay == ShopPayWith.Points
                ? Tx($"shop-reserve:{id}", user, -cost, PointReason.ShopSpend, reservedAt, null, "ShopReservation", id)
                : null;
            var reservation = new ShopReservation
            {
                Id = id, WorkspaceId = gymId, ReservationNumber = nextNumber++, UserId = user, ItemId = item.Id, Quantity = p.Qty,
                Status = p.Status, PayWith = pay, PointsSpent = pay == ShopPayWith.Points ? cost : 0, SpendTransactionId = spend?.Id,
                ReservedAt = reservedAt, ExpiresAt = reservedAt.AddHours(item.ReservationValidHours), CreatedBy = Author,
            };
            switch (p.Status)
            {
                case ShopReservationStatus.Collected:
                    reservation.CollectedAt = reservedAt.AddHours(3);
                    reservation.HandledByUserId = frontId;
                    break;
                case ShopReservationStatus.Cancelled:
                    reservation.HandledByUserId = p.Member == 12 ? managerId : null; // 12 was cancelled by staff, 11 by the member
                    if (cost > 0 && pay == ShopPayWith.Points)
                        Tx($"shop-cancel:{id}", user, cost, PointReason.ShopRefund, reservedAt.AddHours(2), null, "ShopReservation", id);
                    break;
                case ShopReservationStatus.Expired:
                    if (cost > 0 && pay == ShopPayWith.Points)
                        Tx($"shop-expire:{id}", user, cost, PointReason.ShopRefund, reservation.ExpiresAt, null, "ShopReservation", id);
                    break;
            }

            if (p.Status is ShopReservationStatus.Reserved or ShopReservationStatus.Collected)
                soldByItem[item.Id] = soldByItem.GetValueOrDefault(item.Id) + p.Qty;
            if (p.Status == ShopReservationStatus.Reserved)
                reservationNotices.Add(Notice(gymId, frontId, user, $"reservation:{id}", NotificationType.Success,
                    $"Reservation R-{reservation.ReservationNumber:D4} is ready",
                    $"Your {item.Name} is waiting at the front desk until {reservation.ExpiresAt:yyyy-MM-dd HH:mm} UTC.",
                    "ShopReservation", id, reservedAt.AddMinutes(5), read: false));
            reservations.Add(reservation);
        }

        // Stock is what the product started with minus what is held or sold (cancelled and expired reservations gave it back).
        foreach (var item in items.Values.Where(i => newItemIds.Contains(i.Id) && i.TrackStock))
            item.StockQuantity = Math.Max(0, (item.StockQuantity ?? 0) - soldByItem.GetValueOrDefault(item.Id));

        await Add(categories.Values);
        await Add(items.Values.Where(i => newItemIds.Contains(i.Id)));
        await Add(reservations);
        var storedKeys = (await db.PointTransactions.IgnoreQueryFilters()
            .Where(t => t.WorkspaceId == gymId && userIds0.Contains(t.UserId)).Select(t => t.IdempotencyKey).ToListAsync(cancellationToken)).ToHashSet();
        await Add(ledger.Where(t => !storedKeys.Contains(t.IdempotencyKey)));
        if (reservations.Count > 0)
            settings.NextReservationNumber = nextNumber;

        // ---- 6. Badges -----------------------------------------------------------------------------------------------
        var badges = PointsCatalog.Badges.ToDictionary(b => b.Code);
        var userBadges = new List<(UserBadge Row, Core.Domain.Points.Badge Badge)>();
        void Award(Guid user, string code, DateTimeOffset at)
        {
            if (!activeIds.Contains(user))
                return;
            var badge = badges[code];
            userBadges.Add((new UserBadge
            {
                Id = DemoIds.For($"userbadge:forge:{user}:{code}"), WorkspaceId = gymId, UserId = user, BadgeId = badge.Id, AwardedAt = at, CreatedBy = Author,
            }, badge));
        }

        DateTimeOffset EndOfDay(DateOnly d) => GymTime.LocalDayRangeUtc(d, timeZone).EndUtc.AddHours(-2);
        var checkInAt = accepted.ToDictionary(c => c.Id, c => c.CheckedInAt);
        foreach (var (user, rows) in byUser.Where(p => activeIds.Contains(p.Key)))
        {
            Award(user, "FirstStep", rows[0].CheckedInAt);
            var s = streaks[user];
            if (s.FourthWeekEnd is { } four)
                Award(user, "Regular", EndOfDay(four));
            if (s.TwelfthWeekEnd is { } twelve)
                Award(user, "IronHabit", EndOfDay(twelve));
            var back = ledger.Where(t => t.UserId == user && t.IdempotencyKey.StartsWith("comeback:")).OrderBy(t => t.OccurredAt).FirstOrDefault();
            if (back is not null)
                Award(user, "Comeback", back.OccurredAt);
        }

        foreach (var referral in memberships.Where(m => m.ReferredByUserId is not null && byUser.ContainsKey(m.UserId)))
        {
            var first = byUser[referral.UserId][0].CheckedInAt;
            if (first <= (referral.ApprovedAt ?? referral.JoinedAt).AddDays(BadgeRules.RecruiterWindowDays))
                Award(referral.ReferredByUserId!.Value, "Recruiter", first);
        }

        foreach (var p in participants)
        {
            Award(p.UserId, "Challenger", challengeTo);
            if (p.FinalRank <= 3)
                Award(p.UserId, "Podium", challengeTo);
        }

        var heldBadges = (await db.UserBadges.IgnoreQueryFilters().Where(b => b.WorkspaceId == gymId)
            .Select(b => new { b.UserId, b.BadgeId }).ToListAsync(cancellationToken)).Select(b => (b.UserId, b.BadgeId)).ToHashSet();
        await Add(userBadges.Select(b => b.Row).Where(b => !heldBadges.Contains((b.UserId, b.BadgeId))));

        // ---- 7. Notifications: a few for every member -----------------------------------------------------------------
        var notices = new List<(Notification Notice, UserNotification Recipient)>();
        var announceDouble = now.AddDays(-(today.DayNumber - doubleStart.DayNumber) - 2);
        var announceShop = now.AddDays(-9);
        foreach (var (n, user) in wanted.Where(p => activeIds.Contains(p.Value)))
        {
            var joined = joinedAt[user];
            notices.Add(Notice(gymId, adminId, user, $"welcome:{user}", NotificationType.Info, "Welcome to Iron Forge Fitness",
                "Scan the QR code at the door to check in and start earning points.", null, null, joined.AddHours(1), read: true));
            if (announceDouble > joined)
                notices.Add(Notice(gymId, adminId, user, "announce:double", NotificationType.Announcement, "Double points this weekend",
                    "Every check-in on Saturday and Sunday earns double points. See you there!", null, null, announceDouble,
                    read: Hash($"read:{n}:double") % 4 != 0, TargetScope.ByWorkspace));
            // Two tips a day or two after joining, so even a new member has a few notices.
            notices.Add(Notice(gymId, adminId, user, $"tip:invite:{user}", NotificationType.Info, "Invite a friend",
                "Share your invite code from the profile page and train together.", null, null,
                joined.AddDays(2) < now ? joined.AddDays(2) : now.AddHours(-1), read: Hash($"read:{n}:invite") % 2 == 0));
            notices.Add(Notice(gymId, adminId, user, $"tip:streak:{user}", NotificationType.Info, "Build a streak",
                "Train at least three times a week to grow your streak and earn bonus points.", null, null,
                joined.AddDays(3) < now ? joined.AddDays(3) : now.AddHours(-1), read: false));
            if (announceShop > joined)
                notices.Add(Notice(gymId, adminId, user, "announce:shop", NotificationType.Announcement, "New in the shop",
                    "Protein bars, shakes and club T-shirts are now available to reserve in the app.", null, null, announceShop,
                    read: Hash($"read:{n}:shop") % 3 != 0, TargetScope.ByWorkspace));
        }

        foreach (var (row, badge) in userBadges.Where(b => activeIds.Contains(b.Row.UserId)))
            notices.Add(Notice(gymId, adminId, row.UserId, $"badge:{badge.Code}:{row.UserId}", NotificationType.Success, $"New badge: {badge.Name}",
                badge.Description, "Badge", badge.Id, row.AwardedAt, read: row.AwardedAt < now.AddDays(-3)));
        foreach (var p in participants)
            notices.Add(Notice(gymId, adminId, p.UserId, $"challenge-result:{p.UserId}", NotificationType.Success, "The 28-day challenge has ended",
                p.FinalRank <= 3 ? $"You finished number {p.FinalRank} and won bonus points." : $"You finished number {p.FinalRank} with {p.Score} check-ins.",
                "Challenge", ChallengeId, challengeTo, read: true));
        notices.AddRange(reservationNotices);

        await Add(notices.Select(x => x.Notice));
        await Add(notices.Select(x => x.Recipient));
        await db.SaveChangesAsync(cancellationToken);

        // ---- 8. The stored summary of every member, from the ledger now in the database ---------------------------------
        var todayRange = GymTime.LocalDayRangeUtc(today, timeZone);
        var userIds = wanted.Values.ToList();
        var sums = await db.PointTransactions.IgnoreQueryFilters()
            .Where(t => t.WorkspaceId == gymId && userIds.Contains(t.UserId))
            .GroupBy(t => t.UserId)
            .Select(g => new
            {
                UserId = g.Key,
                Balance = g.Sum(t => t.Points),
                Lifetime = g.Where(t => t.Points > 0 && t.Reason != PointReason.ShopRefund).Sum(t => t.Points),
                Today = g.Where(t => t.Reason == PointReason.Rule && t.OccurredAt >= todayRange.StartUtc && t.OccurredAt < todayRange.EndUtc)
                    .Sum(t => t.Points),
            }).ToListAsync(cancellationToken);
        var storedPoints = await db.MemberPoints.IgnoreQueryFilters().Where(m => m.WorkspaceId == gymId && userIds.Contains(m.UserId))
            .ToDictionaryAsync(m => m.UserId, cancellationToken);
        foreach (var s in sums.Where(s => activeIds.Contains(s.UserId)))
        {
            var level = PointsCatalog.Levels.Last(l => s.Lifetime >= l.MinLifetimePoints).LevelNumber;
            var streak = streaks.GetValueOrDefault(s.UserId);
            if (!storedPoints.TryGetValue(s.UserId, out var row))
            {
                row = new MemberPoints { WorkspaceId = gymId, UserId = s.UserId };
                db.MemberPoints.Add(row);
                created++;
            }
            else
            {
                existing++;
            }

            row.Balance = s.Balance;
            row.LifetimePoints = s.Lifetime;
            row.LevelNumber = level;
            row.StreakWeeks = streak.Streak;
            row.BestStreakWeeks = streak.Best;
            row.StreakWeekStart = streak.Counted;
            row.EarnedToday = s.Today;
            row.EarnedTodayDate = s.Today > 0 ? today : null;
            row.LastCheckInDate = byUser.TryGetValue(s.UserId, out var mine) ? mine[^1].LocalDate : null;
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Demo seed B (members): {Created} rows added.", created);
        return new DemoSeedResult(created, existing);
    }
}
