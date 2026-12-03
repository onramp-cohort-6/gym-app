using Core.Application.Common.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Core.Api.Hubs;

[Authorize]
public sealed class JobsHub(ICallerContextService callerContextService) : Hub
{
    /// <summary>Under <c>/api/v1</c> like every other route (and like <see cref="NotificationHub.Path"/>), so it goes
    /// through the same proxies and matches the client's <c>VITE_API_BASE_URL</c> + <c>/hubs/jobs</c>. Used by both
    /// <c>MapHub</c> and the query-string token hook.</summary>
    public const string Path = "/api/v1/hubs/jobs";

    public override async Task OnConnectedAsync()
    {
        // Flagged sessions get the allow-listed calls and nothing else — the flag is
        // re-read from the DB per connection, so it clears the moment credentials rotate.
        var caller = await callerContextService.GetAsync(Context.ConnectionAborted);
        if (caller.IsSuccess && caller.Value!.MustChangeCredentials)
        {
            Context.Abort();
            return;
        }

        await base.OnConnectedAsync();
    }

    public async Task JoinRun(Guid runId)
    {
        await EnsureSuperAdminAsync();
        await Groups.AddToGroupAsync(Context.ConnectionId, $"run:{runId}");
    }

    public async Task LeaveRun(Guid runId)
    {
        await EnsureSuperAdminAsync();
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"run:{runId}");
    }

    public async Task JoinJobs()
    {
        await EnsureSuperAdminAsync();
        await Groups.AddToGroupAsync(Context.ConnectionId, "jobs");
    }

    private async Task EnsureSuperAdminAsync()
    {
        var caller = await callerContextService.GetAsync();
        if (!caller.IsSuccess || !caller.Value!.IsPlatformAdmin)
            throw new HubException("Jobs.SuperAdminOnly");
    }
}
