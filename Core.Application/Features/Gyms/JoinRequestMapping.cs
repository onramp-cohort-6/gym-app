using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Identity;

namespace Core.Application.Features.Gyms;

/// <summary>A waiting membership row as the person who asked sees it.</summary>
internal static class JoinRequestMapping
{
    public static MyJoinRequestDto ToDto(WorkspaceMembership membership, string gymName, string? logoUrl) => new(
        membership.Id, membership.WorkspaceId, gymName, logoUrl,
        membership.JoinSource == JoinSource.Directory ? JoinRequestSource.Directory : JoinRequestSource.Code,
        membership.JoinedAt);
}
