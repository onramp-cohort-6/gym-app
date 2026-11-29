using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Account.Commands.RevokeSession;

[RequiresFeature(FeatureRegistry.Keys.Sessions)]
public sealed record RevokeSessionCommand(Guid SessionId) : ICommand, IRequireVerifiedEmail;
