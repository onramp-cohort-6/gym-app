using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Workspaces.Commands.UploadWorkspaceLogo;

public sealed class UploadWorkspaceLogoCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IImageProcessor imageProcessor,
    IFileStorageService fileStorageService,
    IActivityLogService activityLogService,
    ILogger<UploadWorkspaceLogoCommandHandler> logger) : IRequestHandler<UploadWorkspaceLogoCommand, Result<string>>
{
    public async Task<Result<string>> Handle(UploadWorkspaceLogoCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<string>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, caller.WorkspaceId, workspaceMembershipRepository, cancellationToken))
            return Result<string>.Failure(Error.Forbidden(
                "Workspace.NotAdmin", "You must be an admin of this workspace to change its logo."));

        var workspace = await workspaceRepository.GetByIdAsync(caller.WorkspaceId, cancellationToken);
        if (workspace is null)
            return Result<string>.Failure(Error.NotFound("Workspace.NotFound", "Workspace not found."));

        // Validate and re-encode first so a rejected file never costs the existing logo.
        var processResult = await imageProcessor.ProcessAvatarAsync(request.FileStream, request.ContentType, cancellationToken);
        if (!processResult.IsSuccess)
        {
            logger.LogWarning("Workspace logo rejected — WorkspaceId={WorkspaceId} Reason={Reason}", workspace.Id, processResult.Error.Message);
            return Result<string>.Failure(processResult.Error);
        }

        var fileName = $"workspace_{workspace.Id:N}_{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}_{Guid.NewGuid().ToString("N")[..8]}.webp";
        var url = await fileStorageService.UploadAsync(processResult.Value!, fileName, "image/webp", cancellationToken);

        var previousUrl = workspace.LogoUrl;
        workspace.LogoUrl = url;
        await workspaceRepository.SaveChangesAsync(cancellationToken);

        if (previousUrl is not null && previousUrl != url)
            await fileStorageService.DeleteAsync(previousUrl, cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: workspace.Id,
            entityType: "Workspace",
            entityId: workspace.Id,
            action: "LogoChanged",
            metadata: null,
            cancellationToken: cancellationToken);

        logger.LogInformation("Workspace logo uploaded — WorkspaceId={WorkspaceId} by CallerUserId={CallerId}", workspace.Id, caller.UserId);

        return Result<string>.Success(url);
    }
}
