using Core.Application.Common.Interfaces;

namespace Core.Application.Common.Notifications;

/// <summary>Default <see cref="IGymMembershipEvents"/>: nothing listens yet.</summary>
public sealed class NoOpGymMembershipEvents : IGymMembershipEvents
{
    public Task MemberActivatedAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default) => Task.CompletedTask;
}
