using Core.Application.Common.Interfaces;

namespace Core.Test.Infrastructure;

/// <summary>An <see cref="IWebhookEventPublisher"/> that does nothing, for tests that construct <c>ActivityLogService</c> by hand.</summary>
public sealed class NoOpWebhookEventPublisher : IWebhookEventPublisher
{
    /// <inheritdoc />
    public Task PublishFromActivityAsync(
        Guid workspaceId, string entityType, Guid entityId, string action, Guid? performedBy, string? metadata,
        CancellationToken cancellationToken = default) => Task.CompletedTask;
}
