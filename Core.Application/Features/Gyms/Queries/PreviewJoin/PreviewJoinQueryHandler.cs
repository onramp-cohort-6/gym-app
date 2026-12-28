using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Gyms;
using Core.Domain.Identity;

namespace Core.Application.Features.Gyms.Queries.PreviewJoin;

public sealed class PreviewJoinQueryHandler(
    ICallerContextService callerContextService,
    IGymRepository gymRepository,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IGymBlockRepository blocks) : IRequestHandler<PreviewJoinQuery, Result<JoinPreviewDto>>
{
    private static readonly Error InvalidCode = Error.NotFound("Gym.InvalidJoinCode", "This join code is not valid.");

    public async Task<Result<JoinPreviewDto>> Handle(PreviewJoinQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<JoinPreviewDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        // Same refusal as the join: a key or a support session is not a person joining a gym.
        if (caller.IsApiKey || caller.IsSupportSession)
            return Result<JoinPreviewDto>.Failure(Error.Forbidden("Gym.JoinNotAllowed", "This credential cannot join a gym."));

        var target = await gymRepository.FindJoinTargetAsync(JoinCodes.Normalize(request.Code), cancellationToken);
        if (target?.Settings is not { JoinCodeActive: true } settings)
            return Result<JoinPreviewDto>.Failure(InvalidCode);

        var workspace = await workspaceRepository.GetByIdAsync(settings.WorkspaceId, cancellationToken);
        if (workspace is null || !workspace.IsUsable || !workspace.IsGym)
            return Result<JoinPreviewDto>.Failure(InvalidCode);

        // Only the current Active or Pending row blocks a join: an old Rejected or Left row does not.
        var existing = await workspaceMembershipRepository.GetAsync(caller.UserId, workspace.Id, cancellationToken);
        if (existing is { Status: MembershipStatus.Active or MembershipStatus.Pending })
            return Result<JoinPreviewDto>.Failure(Error.Conflict("Gym.AlreadyMember", "You already have a membership in this gym."));

        // A blocked person gets the answer of a wrong code.
        if (await blocks.IsBlockedAsync(workspace.Id, caller.UserId, cancellationToken))
            return Result<JoinPreviewDto>.Failure(InvalidCode);

        var name = string.IsNullOrWhiteSpace(workspace.DisplayName) ? workspace.Name : workspace.DisplayName;
        return Result<JoinPreviewDto>.Success(new JoinPreviewDto(
            name, workspace.LogoUrl, settings.Address, settings.Description, target.ReferrerUserId is null ? JoinCodeKind.Gym : JoinCodeKind.Member, settings.JoinRequiresApproval));
    }
}
