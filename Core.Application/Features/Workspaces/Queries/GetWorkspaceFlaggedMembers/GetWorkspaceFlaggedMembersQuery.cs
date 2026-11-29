using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Workspaces.Queries.GetWorkspaceFlaggedMembers;

/// <summary>Members whose email domain is not among the organisation's allowed domains (admin only). Flagged, never removed.</summary>
public sealed record GetWorkspaceFlaggedMembersQuery(Guid WorkspaceId) : IQuery<IReadOnlyList<FlaggedMemberDto>>;

public sealed record FlaggedMemberDto(Guid UserId, string Email, string? FirstName, string? LastName, string Domain);
