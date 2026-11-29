using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Changelog.Common;

namespace Core.Application.Features.Changelog.Queries.GetChangelogReleaseById;

public sealed class GetChangelogReleaseByIdQueryHandler(
    IChangelogRepository changelogRepository) : IRequestHandler<GetChangelogReleaseByIdQuery, Result<ChangelogReleaseResponse>>
{
    public async Task<Result<ChangelogReleaseResponse>> Handle(GetChangelogReleaseByIdQuery request, CancellationToken cancellationToken)
    {
        var release = await changelogRepository.GetByIdWithEntriesAsync(request.ChangelogReleaseId, cancellationToken);
        if (release is null)
            return Result<ChangelogReleaseResponse>.Failure(Error.NotFound("Changelog.NotFound", "Changelog release not found."));

        var response = new ChangelogReleaseResponse(
            release.Id,
            release.Version,
            release.ReleasedAt,
            release.Entries
                .OrderBy(e => e.SortOrder)
                .Select(e => new ChangelogEntryResponse(e.Id, e.Type, e.Description))
                .ToList());

        return Result<ChangelogReleaseResponse>.Success(response);
    }
}
