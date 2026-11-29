using Core.Domain.Changelog;

namespace Core.Application.Features.Changelog.Common;

public sealed record ChangelogEntryResponse(
    Guid Id,
    ChangelogEntryType Type,
    string Description);

public sealed record ChangelogReleaseResponse(
    Guid Id,
    string Version,
    DateTimeOffset ReleasedAt,
    IReadOnlyList<ChangelogEntryResponse> Entries);
