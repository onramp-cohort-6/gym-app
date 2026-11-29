using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Users.Commands.RestoreUser;

[RequiresFeature(FeatureRegistry.Keys.Users)]
public sealed record RestoreUserCommand(Guid UserId) : ICommand;
