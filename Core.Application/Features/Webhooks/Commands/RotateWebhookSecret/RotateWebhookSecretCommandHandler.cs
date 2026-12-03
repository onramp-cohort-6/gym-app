using System.Text.Json;
using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Webhooks;
using Core.Application.Features.Webhooks.Common;

namespace Core.Application.Features.Webhooks.Commands.RotateWebhookSecret;

public sealed class RotateWebhookSecretCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IWebhookRepository webhookRepository,
    IWebhookSecretProtector secretProtector,
    IActivityLogService activityLogService) : IRequestHandler<RotateWebhookSecretCommand, Result<WebhookWithSecretResponse>>
{
    public async Task<Result<WebhookWithSecretResponse>> Handle(RotateWebhookSecretCommand request, CancellationToken cancellationToken)
    {
        var access = await WebhookAccess.RequireAdminAsync(callerContextService, membershipRepository, request.WorkspaceId, cancellationToken);
        if (!access.IsSuccess)
            return Result<WebhookWithSecretResponse>.Failure(access.Error);

        var subscription = await webhookRepository.GetByIdAsync(request.WorkspaceId, request.WebhookId, cancellationToken);
        if (subscription is null)
            return Result<WebhookWithSecretResponse>.Failure(WebhookAccess.NotFound);

        var secret = WebhookSecret.Generate();
        subscription.SecretEncrypted = secretProtector.Encrypt(secret);
        subscription.SecretHint = WebhookSecret.Hint(secret);
        await webhookRepository.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(
            userId: access.Value!.UserId,
            workspaceId: request.WorkspaceId,
            entityType: "Webhook",
            entityId: subscription.Id,
            action: "SecretRotated",
            metadata: JsonSerializer.Serialize(new { name = subscription.Name }),
            cancellationToken: cancellationToken);

        return Result<WebhookWithSecretResponse>.Success(new WebhookWithSecretResponse(WebhookResponse.From(subscription), secret));
    }
}
