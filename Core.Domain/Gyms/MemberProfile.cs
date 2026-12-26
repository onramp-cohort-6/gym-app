using Core.Domain.Common;
using Core.Domain.Identity;

namespace Core.Domain.Gyms;

public enum ExperienceLevel
{
    Beginner = 1,
    Intermediate = 2,
    Advanced = 3
}

/// <summary>
/// What a member says about themselves in one gym, one row per membership (the primary key is the membership id).
/// Carries its own <see cref="WorkspaceId"/>, which must equal the membership's (the handler that creates it copies it).
/// </summary>
public sealed class MemberProfile : IGymScoped
{
    /// <summary>Length of a member's personal invite code.</summary>
    public const int InviteCodeLength = 10;

    public Guid WorkspaceMembershipId { get; set; }
    public WorkspaceMembership WorkspaceMembership { get; set; } = null!;

    public Guid WorkspaceId { get; set; }

    /// <summary>Number the front desk uses to find the member.</summary>
    public string? MemberNumber { get; set; }
    public string? Bio { get; set; }

    /// <summary>Used by buddy matching.</summary>
    public string? Goals { get; set; }
    public ExperienceLevel? ExperienceLevel { get; set; }

    /// <summary>Days and hours as JSON.</summary>
    public string? PreferredTimes { get; set; }

    public bool LookingForPartner { get; set; }
    public bool ShowOnLeaderboard { get; set; } = true;

    /// <summary>Off: no push is sent to this member for this gym. Every notification still appears in the in-app list.</summary>
    public bool PushEnabled { get; set; } = true;

    /// <summary>
    /// Off: likes, comments, new posts, badges and challenge results are not added to the in-app list; every other
    /// notification is always added.
    /// </summary>
    public bool InAppEnabled { get; set; } = true;

    /// <summary>
    /// The member's personal invite code (10 characters, made on first use). Unique across all gyms, so
    /// <c>POST /gyms/join</c> can resolve it without a gym. Gym join codes are 8 characters, so the two never clash.
    /// </summary>
    public string? InviteCode { get; set; }
}
