using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Changelog;

namespace Core.Application.Features.Changelog.Commands.AddChangelogEntry;

public sealed class AddChangelogEntryCommandHandler(
    ICallerContextService callerContextService,
    IChangelogRepository changelogRepository) : IRequestHandler<AddChangelogEntryCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(AddChangelogEntryCommand request, CancellationToken cancellationToken)
    {
        var denied = await ChangelogGuard.RequirePlatformAdminAsync(callerContextService, cancellationToken);
        if (denied is not null)
            return Result<Guid>.Failure(denied);

        var release = await changelogRepository.GetByIdWithEntriesAsync(request.ChangelogReleaseId, cancellationToken);
        if (release is null)
            return Result<Guid>.Failure(Error.NotFound("Changelog.NotFound", "Changelog release not found."));

        var entry = new ChangelogEntry
        {
            Id = Guid.NewGuid(),
            ChangelogReleaseId = release.Id,
            Type = request.Type,
            Description = request.Description,
            SortOrder = release.Entries.Count
        };

        changelogRepository.AddEntry(entry);
        await changelogRepository.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(entry.Id);
    }
}
