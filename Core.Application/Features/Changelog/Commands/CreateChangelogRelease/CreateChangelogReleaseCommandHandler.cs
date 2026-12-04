using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Changelog;

namespace Core.Application.Features.Changelog.Commands.CreateChangelogRelease;

public sealed class CreateChangelogReleaseCommandHandler(
    ICallerContextService callerContextService,
    IChangelogRepository changelogRepository) : IRequestHandler<CreateChangelogReleaseCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateChangelogReleaseCommand request, CancellationToken cancellationToken)
    {
        var denied = await ChangelogGuard.RequirePlatformAdminAsync(callerContextService, cancellationToken);
        if (denied is not null)
            return Result<Guid>.Failure(denied);

        if (await changelogRepository.ExistsByVersionAsync(request.Version, cancellationToken))
            return Result<Guid>.Failure(Error.Conflict("Changelog.VersionAlreadyExists", "A release with this version already exists."));

        var release = new ChangelogRelease
        {
            Id = Guid.NewGuid(),
            Version = request.Version,
            ReleasedAt = request.ReleasedAt
        };

        for (var i = 0; i < request.Entries.Count; i++)
        {
            var entry = request.Entries[i];
            release.Entries.Add(new ChangelogEntry
            {
                Id = Guid.NewGuid(),
                ChangelogReleaseId = release.Id,
                Type = entry.Type,
                Description = entry.Description,
                SortOrder = i
            });
        }

        changelogRepository.Add(release);
        await changelogRepository.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(release.Id);
    }
}
