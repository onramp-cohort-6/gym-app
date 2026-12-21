using Core.Application.Features.Challenges.Contracts;
using Core.Application.Features.Gyms.Contracts;
using static Core.Api.Stubs.Samples.GymSamples;

namespace Core.Api.Stubs.Samples;

/// <summary>M5 samples: one active, one ended and one draft challenge with standings.</summary>
public static class ChallengeSamples
{
    private static readonly IReadOnlyList<ChallengeRewardDto> Rewards = [new(1, 150), new(2, 100), new(3, 50)];

    public static readonly ChallengeDto December = new(Guid.Parse("6a1d0005-0001-4000-8000-000000000001"), "December 20 Visits",
        "Check in 20 times before the end of the year. The top three earn bonus points.", Guid.Parse("6a1d0005-0002-4000-8000-000000000001"),
        "https://cdn.example.com/challenges/december-20.webp", ChallengeMetric.CheckIns, new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero),
        new(2026, 12, 31, 21, 59, 0, TimeSpan.Zero), ChallengeStatus.Active, 37, true, Rewards, 11, 4);

    public static readonly ChallengeDto November = new(Guid.Parse("6a1d0005-0001-4000-8000-000000000002"), "November Kickstart",
        "Twelve visits in November.", null, null, ChallengeMetric.CheckIns, new(2026, 11, 1, 0, 0, 0, TimeSpan.Zero),
        new(2026, 11, 30, 21, 59, 0, TimeSpan.Zero), ChallengeStatus.Ended, 52, true, Rewards, 13, 7);

    public static readonly ChallengeDto January = new(Guid.Parse("6a1d0005-0001-4000-8000-000000000003"), "New Year Streak",
        "Train three times a week through January.", null, null, ChallengeMetric.CheckIns, new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero),
        new(2027, 1, 31, 21, 59, 0, TimeSpan.Zero), ChallengeStatus.Draft, 0, false, Rewards, null, null);

    public static readonly IReadOnlyList<ChallengeDto> All = [December, November, January];

    public static ChallengeListItemDto Row(ChallengeDto c) => new(c.Id, c.Title, c.CoverUrl, c.StartsAt, c.EndsAt, c.Status, c.ParticipantCount, c.Joined);

    public static readonly IReadOnlyList<ChallengeStandingDto> Standings =
    [
        new(1, Nour.Ref, 16), new(2, Omar.Ref, 14), new(3, Sara.Ref, 12), new(4, Layla.Ref, 11), new(5, Rami.Ref, 7), new(6, Karim.Ref, 2),
    ];
}
