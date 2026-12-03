using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Notifications.Commands.RunNotificationOutboxDispatch;

/// <summary>
/// Body of the tracked <c>NotificationOutboxDispatch</c> job (every minute): sends every due WhatsApp outbox message — retries that
/// reached their backoff time and first attempts whose immediate job was lost — and purges finished messages past the retention
/// window. Returns the number of messages it handled.
/// </summary>
public sealed record RunNotificationOutboxDispatchCommand : ICommand<int>;
