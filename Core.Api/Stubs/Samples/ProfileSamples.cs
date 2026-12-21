using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Identity;
using static Core.Api.Stubs.Samples.GymSamples;

namespace Core.Api.Stubs.Samples;

/// <summary>M1 sample data: Layla's own profile, preferences and invite code.</summary>
public static class ProfileSamples
{
    /// <summary>Layla's member invite code (10 characters, same alphabet as gym codes: no 0, O, 1, I or L).</summary>
    public const string InviteCode = "RH7Q2MXK9P";

    public static readonly MyProfileDto Layla = new(
        GymSamples.Layla.UserId, GymSamples.Layla.FirstName, GymSamples.Layla.LastName, GymSamples.Layla.DisplayName, GymSamples.Layla.AvatarUrl,
        "layla.h", GymSamples.Layla.MemberNumber, "Morning runner, learning to lift.", "Build strength and run a 10K in the spring.",
        ExperienceLevel.Intermediate,
        [
            new PreferredTimeSlot(DayOfWeek.Monday, new TimeOnly(7, 0), new TimeOnly(8, 30)),
            new PreferredTimeSlot(DayOfWeek.Wednesday, new TimeOnly(18, 0), new TimeOnly(19, 30)),
            new PreferredTimeSlot(DayOfWeek.Saturday, new TimeOnly(9, 0), new TimeOnly(10, 30)),
        ],
        new DateOnly(1996, 3, 14), Gender.Female, "Silver", true, true, true, true);

    public static JoinPreviewDto Preview(string code) =>
        new(GymName, LogoUrl, GymSamples.Address, Description, code.Trim().Length == InviteCode.Length ? JoinCodeKind.Member : JoinCodeKind.Gym, RequiresApproval: true);
}
