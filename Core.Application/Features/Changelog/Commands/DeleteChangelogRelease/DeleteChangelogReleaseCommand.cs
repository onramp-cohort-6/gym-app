using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Changelog.Commands.DeleteChangelogRelease;

[RequiresFeature(FeatureRegistry.Keys.Changelog)]
public sealed record DeleteChangelogReleaseCommand(Guid ChangelogReleaseId) : ICommand;
