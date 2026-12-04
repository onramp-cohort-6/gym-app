using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Changelog.Commands.DeleteChangelogEntry;

public sealed class DeleteChangelogEntryCommandHandler(
    ICallerContextService callerContextService,
    IChangelogRepository changelogRepository) : IRequestHandler<DeleteChangelogEntryCommand, Result>
{
    public async Task<Result> Handle(DeleteChangelogEntryCommand request, CancellationToken cancellationToken)
    {
        var denied = await ChangelogGuard.RequirePlatformAdminAsync(callerContextService, cancellationToken);
        if (denied is not null)
            return Result.Failure(denied);

        var release = await changelogRepository.GetByIdWithEntriesAsync(request.ChangelogReleaseId, cancellationToken);
        if (release is null)
            return Result.Failure(Error.NotFound("Changelog.NotFound", "Changelog release not found."));

        // Scoped to entries within this specific release — an EntryId belonging to a
        // different release simply won't be found in this collection.
        var entry = release.Entries.FirstOrDefault(e => e.Id == request.EntryId);
        if (entry is null)
            return Result.Failure(Error.NotFound("Changelog.EntryNotFound", "Changelog entry not found."));

        changelogRepository.RemoveEntry(entry);
        await changelogRepository.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
