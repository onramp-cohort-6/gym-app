using Microsoft.AspNetCore.Http;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Audit;

namespace Core.Infrastructure.Audit;

public sealed class ActivityLogService(
    IHttpContextAccessor httpContextAccessor,
    IActivityLogRepository activityLogRepository,
    IWebhookEventPublisher webhookEventPublisher) : IActivityLogService
{
    public async Task LogAsync(
        Guid? userId,
        Guid? workspaceId,
        string entityType,
        Guid entityId,
        string action,
        string? metadata = null,
        CancellationToken cancellationToken = default)
    {
        var context = httpContextAccessor.HttpContext;
        var eventDetails = metadata; // the webhook payload carries the plain details, without the support-session wrapper below

        // S6: every row written inside a support session says so, with the acting role, so an
        // audit reader can tell "the platform admin acting as role X" from the role's own members.
        if (context?.User?.Claims.Any(c => c.Type == "support_session" && c.Value == "true") == true)
        {
            var actingRole = context.User.Claims.FirstOrDefault(c => c.Type == "acting_role")?.Value;
            object? detail = metadata;
            if (metadata is not null)
            {
                try { detail = System.Text.Json.JsonDocument.Parse(metadata).RootElement.Clone(); }
                catch (System.Text.Json.JsonException) { /* not JSON: keep it as text */ }
            }

            metadata = System.Text.Json.JsonSerializer.Serialize(new
            {
                supportSession = true,
                actingRole,
                detail,
            });
        }

        var ip = context?.Connection.RemoteIpAddress?.ToString();
        var userAgent = context?.Request.Headers["User-Agent"].ToString();

        activityLogRepository.Add(new ActivityLog
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            WorkspaceId = workspaceId,
            EntityType = entityType,
            EntityId = entityId,
            Action = action,
            IpAddress = ip,
            UserAgent = userAgent,
            Metadata = metadata,
            CreatedAt = DateTimeOffset.UtcNow
        });

        await activityLogRepository.SaveChangesAsync(cancellationToken);

        // Phase 14: the same business events feed outbound webhooks. Best-effort and never throws.
        if (workspaceId is { } webhookWorkspaceId)
        {
            await webhookEventPublisher.PublishFromActivityAsync(
                webhookWorkspaceId, entityType, entityId, action, userId, eventDetails, cancellationToken);
        }
    }
}
