using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Changelog.Commands.UpdateChangelogRelease;

[RequiresFeature(FeatureRegistry.Keys.Changelog)]
public sealed record UpdateChangelogReleaseCommand(
    Guid ChangelogReleaseId,
    string? Version,
    DateTimeOffset? ReleasedAt) : ICommand;
