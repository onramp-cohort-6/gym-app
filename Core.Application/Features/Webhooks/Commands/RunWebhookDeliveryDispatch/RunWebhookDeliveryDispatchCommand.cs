using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Webhooks.Commands.RunWebhookDeliveryDispatch;

/// <summary>
/// Body of the tracked <c>WebhookDeliveryDispatch</c> job (every minute): attempts every due delivery — retries that reached
/// their backoff time and first attempts whose immediate job was lost — and purges finished deliveries past the retention
/// window. Returns the number of deliveries it handled.
/// </summary>
public sealed record RunWebhookDeliveryDispatchCommand : ICommand<int>;
