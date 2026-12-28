using Core.Application.Common.Interfaces;

namespace Core.Application.Features.Gyms;

/// <summary>Whom staff may act against (remove, block): people below them, and an Admin another Admin.</summary>
internal static class GymRank
{
    // Level 1 is Admin.
    public static bool MayActOn(CallerContext caller, int targetRoleLevel) =>
        caller.IsPlatformAdmin || targetRoleLevel > caller.RoleLevel || (caller.RoleLevel <= 1 && targetRoleLevel <= 1);
}
