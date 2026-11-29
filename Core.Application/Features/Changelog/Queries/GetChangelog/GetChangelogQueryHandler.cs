using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Changelog.Common;

namespace Core.Application.Features.Changelog.Queries.GetChangelog;

public sealed class GetChangelogQueryHandler(
    IChangelogRepository changelogRepository) : IRequestHandler<GetChangelogQuery, Result<ChangelogListResponse>>
{
    public async Task<Result<ChangelogListResponse>> Handle(GetChangelogQuery request, CancellationToken cancellationToken)
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var pageSize = request.PageSize < 1 ? 20 : request.PageSize > 100 ? 100 : request.PageSize;

        var (items, totalCount) = await changelogRepository.GetPagedAsync(page, pageSize, cancellationToken);

        var data = items.Select(r => new ChangelogReleaseResponse(
            r.Id,
            r.Version,
            r.ReleasedAt,
            r.Entries.Select(e => new ChangelogEntryResponse(e.Id, e.Type, e.Description)).ToList()))
            .ToList();

        return Result<ChangelogListResponse>.Success(new ChangelogListResponse(data, totalCount, page, pageSize));
    }
}
