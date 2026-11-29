using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;
using Core.Application.Features.Changelog.Common;

namespace Core.Application.Features.Changelog.Queries.GetChangelog;

[RequiresFeature(FeatureRegistry.Keys.Changelog)]
public sealed record GetChangelogQuery(int Page = 1, int PageSize = 20) : IQuery<ChangelogListResponse>;

public sealed record ChangelogListResponse(
    IReadOnlyList<ChangelogReleaseResponse> Items,
    int TotalCount,
    int Page,
    int PageSize);
