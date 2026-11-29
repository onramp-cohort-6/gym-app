using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces.Repositories;

public sealed record AssistantSummaryRow(Guid UserId, string? Email, string? Username, string? FirstName, string? LastName, bool IsActive, IReadOnlyList<AssistantGrantRow> Grants);

public sealed record AssistantGrantRow(Guid WorkspaceId, string WorkspaceName, Guid RoleId, string RoleName);

public interface IAssistantGrantRepository
{
    /// <summary>True when the assistant holds exactly this (organisation, role) grant.</summary>
    Task<bool> HasGrantAsync(Guid userId, Guid workspaceId, Guid roleId, CancellationToken cancellationToken = default);

    /// <summary>True when the assistant holds any grant in a workspace where <paramref name="targetUserId"/> is an active member.</summary>
    Task<bool> HasGrantOverMemberAsync(Guid assistantId, Guid targetUserId, CancellationToken cancellationToken = default);

    /// <summary>Replaces the assistant's whole grant set (tracked; the caller saves).</summary>
    Task ReplaceForUserAsync(Guid userId, IReadOnlyCollection<(Guid WorkspaceId, Guid RoleId)> grants, CancellationToken cancellationToken = default);

    /// <summary>Every assistant with its grants, capped.</summary>
    Task<List<AssistantSummaryRow>> ListAsync(int max, CancellationToken cancellationToken = default);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
