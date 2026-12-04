using Microsoft.AspNetCore.Authorization;
using Core.Application.Common.Interfaces;

namespace Core.Api.Authorization;

/// <summary>
/// Answers a <c>Permission:x.y</c> policy. The token's <c>permission</c> claim is only the first gate: it is a snapshot from
/// when the access token was minted (up to 15 minutes, plus clock skew), so on its own a role that just lost a permission
/// would keep exercising it until the token expired. The second gate is the caller's LIVE permission set from
/// <see cref="ICallerContextService"/> (re-read from the database once per request and cached, the same object the handler
/// uses next, so it costs no extra query): a permission the role no longer holds is refused on the very next request,
/// like a removed membership already was.
/// </summary>
public sealed class PermissionAuthorizationHandler(IHttpContextAccessor httpContextAccessor) : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        var hasClaim = context.User.HasClaim(
            c => c.Type == "permission" && string.Equals(c.Value, requirement.Permission, StringComparison.OrdinalIgnoreCase));

        if (!hasClaim)
        {
            return;
        }

        var http = httpContextAccessor.HttpContext;
        var callerContextService = http?.RequestServices.GetService<ICallerContextService>();
        if (callerContextService is not null)
        {
            var live = await callerContextService.GetAsync(http!.RequestAborted);

            // A caller whose context cannot be resolved (membership revoked, user deactivated, support session
            // ended) is left to the handler, which answers with its own precise 401; only a context that resolves
            // and no longer holds the permission is refused here.
            if (live.IsSuccess && !live.Value!.PermissionNames.Contains(requirement.Permission))
            {
                return;
            }
        }

        context.Succeed(requirement);
    }
}
