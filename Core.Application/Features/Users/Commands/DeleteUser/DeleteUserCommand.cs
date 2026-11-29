using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Users.Commands.DeleteUser;

[RequiresFeature(FeatureRegistry.Keys.Users)]
public sealed record DeleteUserCommand(Guid UserId) : ICommand;
