using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Changelog.Commands.DeleteChangelogRelease;

public sealed class DeleteChangelogReleaseCommandHandler(
    ICallerContextService callerContextService,
    IChangelogRepository changelogRepository) : IRequestHandler<DeleteChangelogReleaseCommand, Result>
{
    public async Task<Result> Handle(DeleteChangelogReleaseCommand request, CancellationToken cancellationToken)
    {
        var denied = await ChangelogGuard.RequirePlatformAdminAsync(callerContextService, cancellationToken);
        if (denied is not null)
            return Result.Failure(denied);

        var release = await changelogRepository.GetByIdWithEntriesAsync(request.ChangelogReleaseId, cancellationToken);
        if (release is null)
            return Result.Failure(Error.NotFound("Changelog.NotFound", "Changelog release not found."));

        changelogRepository.Remove(release);
        await changelogRepository.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
