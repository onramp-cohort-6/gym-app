using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Options;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Options;
using Core.Application.Common.Webhooks;
using Core.Application.Features.Webhooks.Common;
using Core.Domain.Webhooks;

namespace Core.Application.Features.Webhooks.Commands.CreateWebhook;

public sealed class CreateWebhookCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IWorkspaceRepository workspaceRepository,
    IWebhookRepository webhookRepository,
    IWebhookUrlGuard urlGuard,
    IWebhookSecretProtector secretProtector,
    IActivityLogService activityLogService,
    IOptions<WebhookOptions> options) : IRequestHandler<CreateWebhookCommand, Result<WebhookWithSecretResponse>>
{
    public async Task<Result<WebhookWithSecretResponse>> Handle(CreateWebhookCommand request, CancellationToken cancellationToken)
    {
        var access = await WebhookAccess.RequireAdminAsync(callerContextService, membershipRepository, request.WorkspaceId, cancellationToken);
        if (!access.IsSuccess)
            return Result<WebhookWithSecretResponse>.Failure(access.Error);
        var caller = access.Value!;

        if (!await workspaceRepository.ExistsAsync(request.WorkspaceId, cancellationToken))
            return Result<WebhookWithSecretResponse>.Failure(Error.NotFound("Workspace.NotFound", "Workspace not found."));

        if (await webhookRepository.CountByWorkspaceAsync(request.WorkspaceId, cancellationToken) >= options.Value.MaxSubscriptionsPerWorkspace)
        {
            return Result<WebhookWithSecretResponse>.Failure(Error.Conflict(
                "Webhook.LimitReached",
                $"A workspace can have at most {options.Value.MaxSubscriptionsPerWorkspace} webhooks. Delete one first."));
        }

        var url = request.Url.Trim();
        var guard = await urlGuard.ValidateAsync(url, cancellationToken);
        if (!guard.IsSuccess)
            return Result<WebhookWithSecretResponse>.Failure(guard.Error);

        var secret = WebhookSecret.Generate();
        var subscription = new WebhookSubscription
        {
            Id = Guid.NewGuid(),
            WorkspaceId = request.WorkspaceId,
            Name = request.Name.Trim(),
            Url = url,
            SecretEncrypted = secretProtector.Encrypt(secret),
            SecretHint = WebhookSecret.Hint(secret),
            EventTypes = request.EventTypes.Distinct(StringComparer.Ordinal).ToList(),
            IsEnabled = true,
        };
        webhookRepository.Add(subscription);
        await webhookRepository.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: request.WorkspaceId,
            entityType: "Webhook",
            entityId: subscription.Id,
            action: "Created",
            metadata: JsonSerializer.Serialize(new { name = subscription.Name, host = new Uri(subscription.Url).Host, eventTypes = subscription.EventTypes }),
            cancellationToken: cancellationToken);

        return Result<WebhookWithSecretResponse>.Success(new WebhookWithSecretResponse(WebhookResponse.From(subscription), secret));
    }
}
