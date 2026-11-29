using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;
using Core.Domain.Changelog;

namespace Core.Application.Features.Changelog.Commands.CreateChangelogRelease;

[RequiresFeature(FeatureRegistry.Keys.Changelog)]
public sealed record ChangelogEntryInput(ChangelogEntryType Type, string Description);

public sealed record CreateChangelogReleaseCommand(
    string Version,
    DateTimeOffset ReleasedAt,
    IReadOnlyList<ChangelogEntryInput> Entries) : ICommand<Guid>;
