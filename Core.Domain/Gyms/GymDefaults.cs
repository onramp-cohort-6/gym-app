namespace Core.Domain.Gyms;

/// <summary>Constants of the gym module that must stay stable (they name seeded rows).</summary>
public static class GymDefaults
{
    /// <summary>
    /// Role a person gets when joining a gym with its join code: the seeded global "User" role (level 2).
    /// Temporary: the dedicated Member role is seeded by the gym permissions PR, which then replaces this id.
    /// </summary>
    public static readonly Guid JoinRoleId = Guid.Parse("00000000-0000-0000-0000-000000000002");
}
