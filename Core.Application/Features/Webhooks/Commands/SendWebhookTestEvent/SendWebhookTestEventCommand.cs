using Core.Application.Common.Cqrs;
using Core.Application.Features.Webhooks.Common;

namespace Core.Application.Features.Webhooks.Commands.SendWebhookTestEvent;

/// <summary>
/// Sends one signed <c>webhook.test</c> event to the endpoint right now (a single attempt, no retries) and returns the
/// delivery with its outcome. Works on a disabled endpoint; never counts against the endpoint's failure streak. Limited
/// per endpoint per minute (<c>Webhook.TestTooFrequent</c>).
/// </summary>
public sealed record SendWebhookTestEventCommand(Guid WorkspaceId, Guid WebhookId) : ICommand<WebhookDeliveryDetailResponse>;
