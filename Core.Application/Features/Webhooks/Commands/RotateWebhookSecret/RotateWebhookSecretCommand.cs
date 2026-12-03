using Core.Application.Common.Cqrs;
using Core.Application.Features.Webhooks.Common;

namespace Core.Application.Features.Webhooks.Commands.RotateWebhookSecret;

/// <summary>
/// Replaces an endpoint's signing secret with a new one. The old secret stops being used immediately (deliveries already
/// waiting are signed with the new one); the new plain secret is returned once.
/// </summary>
public sealed record RotateWebhookSecretCommand(Guid WorkspaceId, Guid WebhookId) : ICommand<WebhookWithSecretResponse>;
