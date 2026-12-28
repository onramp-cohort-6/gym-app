using Core.Application.Features.Gyms.Contracts;
using static Core.Api.Stubs.Samples.GymSamples;

namespace Core.Api.Stubs.Samples;

/// <summary>Gym discovery samples (M1.21-A) for the stubs still left: join requests and blocks.</summary>
public static class DirectorySamples
{
    private static readonly Guid CoastGymId = Guid.Parse("6a1d0000-0000-4000-8000-000000000002");
    private static readonly Guid CitadelGymId = Guid.Parse("6a1d0000-0000-4000-8000-000000000003");

    private static readonly IReadOnlyList<GymOpeningHoursDto> Hours = Enum.GetValues<DayOfWeek>()
        .Where(day => day != DayOfWeek.Sunday)
        .Select(day => new GymOpeningHoursDto(day, new TimeOnly(6, 0), new TimeOnly(22, 0)))
        .ToList();

    /// <summary>Three listed gyms: a full profile, one with a hidden phone and one with only the required fields.</summary>
    public static readonly IReadOnlyList<DirectoryGymDto> Gyms =
    [
        new(GymId, GymName, LogoUrl, Description, "Beirut", "Hamra", Address, Latitude, Longitude, Hours, ["Showers", "Lockers", "Wifi"], Phone),
        new(CoastGymId, "Coast Fitness", null, "Pool and sauna by the sea.", "Jounieh", "Kaslik", "Sea Road, Kaslik", 33.9808m, 35.6178m,
            Hours, ["Parking", "Pool", "Sauna", "Showers"], null),
        new(CitadelGymId, "نادي القلعة", null, null, "Tripoli", null, "شارع عزمي، طرابلس", 34.4367m, 35.8497m, [], [], null),
    ];

    /// <summary>The gym with <paramref name="gymId"/>; an unknown id gets the first sample (stubs never 404).</summary>
    public static DirectoryGymDto Gym(Guid gymId) => Gyms.FirstOrDefault(g => g.GymId == gymId) ?? Gyms[0];

    public static readonly IReadOnlyList<MyJoinRequestDto> MyRequests =
    [
        new(Guid.Parse("6a1d0002-0000-4000-8000-000000000001"), CoastGymId, "Coast Fitness", null, JoinRequestSource.Directory, Now.AddHours(-5)),
        new(Guid.Parse("6a1d0002-0000-4000-8000-000000000002"), GymId, GymName, LogoUrl, JoinRequestSource.Code, Now.AddDays(-2)),
    ];

    /// <summary>A new request for <paramref name="gymId"/>.</summary>
    public static MyJoinRequestDto Sent(Guid gymId)
    {
        var gym = Gym(gymId);
        return new(Guid.Parse("6a1d0002-0000-4000-8000-000000000003"), gym.GymId, gym.Name, gym.LogoUrl, JoinRequestSource.Directory, Now);
    }

    public static readonly IReadOnlyList<BlockedPersonDto> Blocked =
    [
        new(Guid.Parse("6a1d0001-0000-4000-8000-000000000012"), "Sami Aoun", null, Now.AddDays(-6), Maya.DisplayName),
    ];
}
