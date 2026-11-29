using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Workspaces.Commands.SetWorkspaceDomains;

/// <summary>
/// Sets the allowed email domains of a Managed organisation (replaces the list). Exact,
/// case-insensitive, no wildcard, no sub-domain matching; empty clears the restriction. Platform
/// admin or an Admin-level member. Existing members are never removed: those outside the list are flagged.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.WorkspaceDomains)]
public sealed record SetWorkspaceDomainsCommand(Guid WorkspaceId, IReadOnlyList<string> Domains) : ICommand<SetWorkspaceDomainsResponse>;

public sealed record SetWorkspaceDomainsResponse(IReadOnlyList<string> Domains, int FlaggedMembers);
