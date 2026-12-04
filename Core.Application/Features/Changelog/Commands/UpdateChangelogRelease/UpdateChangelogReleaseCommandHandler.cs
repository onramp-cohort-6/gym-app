using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Changelog.Commands.UpdateChangelogRelease;

public sealed class UpdateChangelogReleaseCommandHandler(
    ICallerContextService callerContextService,
    IChangelogRepository changelogRepository) : IRequestHandler<UpdateChangelogReleaseCommand, Result>
{
    public async Task<Result> Handle(UpdateChangelogReleaseCommand request, CancellationToken cancellationToken)
    {
        var denied = await ChangelogGuard.RequirePlatformAdminAsync(callerContextService, cancellationToken);
        if (denied is not null)
            return Result.Failure(denied);

        var release = await changelogRepository.GetByIdWithEntriesAsync(request.ChangelogReleaseId, cancellationToken);
        if (release is null)
            return Result.Failure(Error.NotFound("Changelog.NotFound", "Changelog release not found."));

        if (request.Version is not null && request.Version != release.Version)
        {
            if (await changelogRepository.ExistsByVersionAsync(request.Version, release.Id, cancellationToken))
                return Result.Failure(Error.Conflict("Changelog.VersionAlreadyExists", "A release with this version already exists."));

            release.Version = request.Version;
        }

        if (request.ReleasedAt is not null) release.ReleasedAt = request.ReleasedAt.Value;

        await changelogRepository.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
