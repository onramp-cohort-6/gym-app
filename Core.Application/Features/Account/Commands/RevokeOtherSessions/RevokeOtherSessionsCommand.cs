using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Account.Commands.RevokeOtherSessions;

[RequiresFeature(FeatureRegistry.Keys.Sessions)]
public sealed record RevokeOtherSessionsCommand : ICommand, IRequireVerifiedEmail;
