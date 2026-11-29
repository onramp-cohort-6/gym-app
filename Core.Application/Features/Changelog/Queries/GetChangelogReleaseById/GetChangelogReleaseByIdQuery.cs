using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;
using Core.Application.Features.Changelog.Common;

namespace Core.Application.Features.Changelog.Queries.GetChangelogReleaseById;

[RequiresFeature(FeatureRegistry.Keys.Changelog)]
public sealed record GetChangelogReleaseByIdQuery(Guid ChangelogReleaseId) : IQuery<ChangelogReleaseResponse>;
