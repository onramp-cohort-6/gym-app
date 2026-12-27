namespace Core.Application.Common.Interfaces;

/// <summary>What other features need to know when a member's standing changes. The chat feature plugs in here; a no-op is registered until then.</summary>
public interface IGymMembershipEvents
{
    /// <summary>The member became Active in the gym (a join request was approved). Called after the save.</summary>
    Task MemberActivatedAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default);
}
