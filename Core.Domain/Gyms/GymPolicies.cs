using Core.Domain.Common;

namespace Core.Domain.Gyms;

/// <summary>
/// Switches written by the platform admin only (never by a gym admin), one row per gym.
/// A missing row means every switch is off.
/// </summary>
public sealed class GymPolicies : IGymScoped
{
    /// <summary>Primary key and foreign key to the gym.</summary>
    public Guid WorkspaceId { get; set; }

    /// <summary>Gym admins may create and edit roles. Default off.</summary>
    public bool AdminsCanManageRoles { get; set; }

    /// <summary>Members may see other members of the same role level.</summary>
    public bool MembersSeeSameLevel { get; set; }

    /// <summary>Members may see members of a higher role level.</summary>
    public bool MembersSeeHigherLevel { get; set; }

    /// <summary>Members may see members of a lower role level.</summary>
    public bool MembersSeeLowerLevel { get; set; }
}
