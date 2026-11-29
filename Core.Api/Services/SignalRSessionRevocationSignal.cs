using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces;
using Core.Api.Hubs;

namespace Core.Api.Services;

/// <summary>
/// SignalR implementation of <see cref="ISessionRevocationSignal"/>: broadcasts a
/// <c>session.revoked</c> message to every connected client, then aborts every open hub
/// connection — SignalR has no force-disconnect through <see cref="IHubContext{THub}"/>,
/// so the per-connection <see cref="Hub.Context"/> tracked by
/// <see cref="HubConnectionRegistry"/> is what actually closes them.
/// </summary>
public sealed class SignalRSessionRevocationSignal(
    IHubContext<NotificationHub> hubContext,
    HubConnectionRegistry connectionRegistry,
    ILogger<SignalRSessionRevocationSignal> logger) : ISessionRevocationSignal
{
    public async Task NotifyAllSessionsRevokedAsync(DateTimeOffset revokedAtUtc, CancellationToken cancellationToken = default)
    {
        await hubContext.Clients.All.SendAsync(
            "session.revoked",
            new { revokedAt = revokedAtUtc },
            cancellationToken);

        var aborted = 0;
        foreach (var hub in connectionRegistry.All)
        {
            try
            {
                hub.Context.Abort();
                aborted++;
            }
            catch (Exception ex)
            {
                // A connection that already closed between the snapshot and the abort is
                // fine — it is gone either way.
                logger.LogDebug(ex, "Hub connection abort skipped — already closed");
            }
        }

        logger.LogInformation(
            "Session revocation broadcast — RevokedAt={RevokedAt} ConnectionsAborted={Aborted}",
            revokedAtUtc, aborted);
    }
}
