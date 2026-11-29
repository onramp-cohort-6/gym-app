using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;
using Core.Domain.Changelog;

namespace Core.Application.Features.Changelog.Commands.AddChangelogEntry;

[RequiresFeature(FeatureRegistry.Keys.Changelog)]
public sealed record AddChangelogEntryCommand(
    Guid ChangelogReleaseId,
    ChangelogEntryType Type,
    string Description) : ICommand<Guid>;
