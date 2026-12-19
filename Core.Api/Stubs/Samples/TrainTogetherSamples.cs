using Core.Application.Features.Ai.Contracts;
using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Gyms.Contracts;
using static Core.Api.Stubs.Samples.GymSamples;

namespace Core.Api.Stubs.Samples;

/// <summary>
/// M8 train-together and M11 buddy samples, seen by Layla. Requests are <c>6a1d0008-0003-…</c>, partnerships
/// <c>6a1d0008-0004-…</c>, buddy suggestions <c>6a1d0011-0005-…</c>. Partnerships point at the direct chats of
/// <see cref="DirectChatSamples"/>: Omar and Sara active, Karim ended (so that chat is read-only).
/// </summary>
public static class TrainTogetherSamples
{
    private static PreferredTimeSlot Slot(DayOfWeek day, int fromHour, int toHour, int toMinute = 0) =>
        new(day, new TimeOnly(fromHour, 0), new TimeOnly(toHour, toMinute));

    /// <summary>A suggested training time given as gym-local (Beirut, UTC+2 in winter) wall-clock time, sent as UTC.</summary>
    private static DateTimeOffset Suggested(int year, int month, int day, int localHour) =>
        new DateTimeOffset(year, month, day, localHour, 0, 0, TimeSpan.FromHours(2)).ToUniversalTime();

    public static readonly IReadOnlyList<PartnershipDto> Partnerships =
    [
        new(Guid.Parse("6a1d0008-0004-4000-8000-000000000001"), Omar.Ref, PartnershipStatus.Active, Now.AddDays(-40), null, DirectChatSamples.OmarChatId),
        new(Guid.Parse("6a1d0008-0004-4000-8000-000000000002"), Sara.Ref, PartnershipStatus.Active, Now.AddDays(-20), null, DirectChatSamples.SaraChatId),
        new(Guid.Parse("6a1d0008-0004-4000-8000-000000000003"), Karim.Ref, PartnershipStatus.Ended, Now.AddDays(-60), Now.AddDays(-9),
            DirectChatSamples.KarimChatId),
    ];

    public static readonly IReadOnlyList<PartnerSearchRowDto> Search =
    [
        new(Nour.UserId, Nour.DisplayName, Nour.AvatarUrl, "أريد أن أتمرن بانتظام ثلاث مرات في الأسبوع", ExperienceLevel.Beginner,
            [Slot(DayOfWeek.Monday, 7, 8, 30), Slot(DayOfWeek.Wednesday, 18, 19, 30)], RequestState.Received, null),
        new(Rami.UserId, Rami.DisplayName, Rami.AvatarUrl, "Get back into running, 5K first.", ExperienceLevel.Intermediate,
            [Slot(DayOfWeek.Saturday, 9, 10, 30)], RequestState.Sent, null),
        new(Karim.UserId, Karim.DisplayName, Karim.AvatarUrl, "Bench 100 kg.", ExperienceLevel.Advanced,
            [Slot(DayOfWeek.Tuesday, 19, 21)], RequestState.Waiting, Now.AddDays(5)),
    ];

    public static readonly IReadOnlyList<PartnerRequestDto> Incoming =
    [
        new(Guid.Parse("6a1d0008-0003-4000-8000-000000000001"), Nour.UserId, Nour.DisplayName, Nour.AvatarUrl,
            "مرحبا! هل تريدين التمرن معي يوم الإثنين صباحاً؟", Suggested(2026, 12, 21, 7), PartnerRequestStatus.Pending,
            Now.AddHours(-6), Now.AddDays(7).AddHours(-6), null),
        new(Guid.Parse("6a1d0008-0003-4000-8000-000000000002"), Sara.UserId, Sara.DisplayName, Sara.AvatarUrl,
            "Want to do Wednesday yoga together?", Suggested(2026, 12, 2, 18), PartnerRequestStatus.Accepted,
            Now.AddDays(-21), Now.AddDays(-14), null),
    ];

    public static readonly IReadOnlyList<PartnerRequestDto> Outgoing =
    [
        new(Guid.Parse("6a1d0008-0003-4000-8000-000000000003"), Rami.UserId, Rami.DisplayName, Rami.AvatarUrl,
            "Saturday morning run on the treadmills?", null, PartnerRequestStatus.Pending, Now.AddDays(-1), Now.AddDays(6), null),
        new(Guid.Parse("6a1d0008-0003-4000-8000-000000000004"), Omar.UserId, Omar.DisplayName, Omar.AvatarUrl,
            "Could you spot me on squats?", Suggested(2026, 11, 9, 7), PartnerRequestStatus.Accepted, Now.AddDays(-41), Now.AddDays(-34), null),
    ];

    public static PartnerRequestDto Request(Guid id) =>
        Incoming.Concat(Outgoing).FirstOrDefault(r => r.Id == id) ?? Incoming[0] with { Id = id };

    public static readonly IReadOnlyList<BuddySuggestionDto> Suggestions =
    [
        new(Guid.Parse("6a1d0011-0005-4000-8000-000000000001"), Nour.UserId, Nour.DisplayName, Nour.AvatarUrl, Search[0].Goals,
            ExperienceLevel.Beginner, Search[0].PreferredTimes,
            "You both train on Monday mornings and want a steady three-visit week. Nour is newer, and you know the morning crowd.",
            ["Monday 07:00 to 08:30", "Goal: consistency", "Both come 3 times a week"]),
        new(Guid.Parse("6a1d0011-0005-4000-8000-000000000002"), Rami.UserId, Rami.DisplayName, Rami.AvatarUrl, Search[1].Goals,
            ExperienceLevel.Intermediate, Search[1].PreferredTimes,
            "You and Rami are both at intermediate level and like Saturday mornings. You also share a running goal.",
            ["Saturday 09:00 to 10:30", "Intermediate level", "Goal: running"]),
    ];
}
