namespace Core.Domain.Gyms;

/// <summary>Constants of the gym module that must stay stable (they name seeded rows).</summary>
public static class GymDefaults
{
    /// <summary>Role a person gets when joining a gym with its join code: the seeded Member role.</summary>
    public static Guid JoinRoleId => GymRoles.MemberId;
}
