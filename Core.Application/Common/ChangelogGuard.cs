using Core.Application.Common.Interfaces;

namespace Core.Application.Common;

/// <summary>
/// The changelog is app-wide (not workspace-scoped), so a write by an ordinary workspace admin would change what every
/// tenant sees. The controller's <c>changelog.write</c> permission is not enough on its own, because the seeded Admin
/// role can be given it per workspace; the write handlers therefore also require a platform admin.
/// </summary>
public static class ChangelogGuard
{
    /// <summary>Returns null when the caller is a platform admin, otherwise the refusal (or the caller-context error).</summary>
    public static async Task<Error?> RequirePlatformAdminAsync(ICallerContextService callerContextService, CancellationToken cancellationToken)
    {
        var caller = await callerContextService.GetAsync(cancellationToken);
        if (!caller.IsSuccess)
            return caller.Error;

        return caller.Value!.IsPlatformAdmin
            ? null
            : Error.Forbidden("Changelog.PlatformAdminOnly", "Only a platform admin can change the changelog.");
    }
}
