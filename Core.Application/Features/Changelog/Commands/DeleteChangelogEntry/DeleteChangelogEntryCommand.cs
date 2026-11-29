using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Changelog.Commands.DeleteChangelogEntry;

[RequiresFeature(FeatureRegistry.Keys.Changelog)]
public sealed record DeleteChangelogEntryCommand(
    Guid ChangelogReleaseId,
    Guid EntryId) : ICommand;
