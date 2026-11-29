using System.IdentityModel.Tokens.Jwt;
using Serilog.Context;

namespace Core.Api.Middleware;

public sealed class UserContextEnrichmentMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var enrichers = new List<IDisposable>();

        var userId = context.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        var workspaceId = context.User.FindFirst("workspace_id")?.Value;

        if (userId is not null)
            enrichers.Add(LogContext.PushProperty("UserId", userId));

        if (workspaceId is not null)
            enrichers.Add(LogContext.PushProperty("WorkspaceId", workspaceId));

        try
        {
            await next(context);
        }
        finally
        {
            foreach (var enricher in enrichers)
                enricher.Dispose();
        }
    }
}
