using Core.Domain.Chat;

namespace Core.Application.Common.Interfaces;

/// <summary>Default for hosts without SignalR (tests, jobs): nothing is sent. <c>Program.cs</c> replaces both with the hub versions.</summary>
public sealed class NullChatEventPublisher : IChatEventPublisher
{
    public Task MessageCreatedAsync(Guid workspaceId, Guid conversationId, Guid messageId, Guid senderUserId, IReadOnlyCollection<Guid>? userIds = null, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task MessageDeletedAsync(Guid workspaceId, Guid conversationId, Guid messageId, MessageStatus status, IReadOnlyCollection<Guid>? userIds = null, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task ConversationReadAsync(Guid workspaceId, Guid conversationId, Guid userId, DateTimeOffset lastReadAt, IReadOnlyCollection<Guid>? userIds = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
}

/// <inheritdoc cref="NullChatEventPublisher"/>
public sealed class NullGymGroupEviction : IGymGroupEviction
{
    public Task EvictAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default) => Task.CompletedTask;
}
