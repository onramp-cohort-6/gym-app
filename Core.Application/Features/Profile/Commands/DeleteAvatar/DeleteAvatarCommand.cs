using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Profile.Commands.DeleteAvatar;

public sealed record DeleteAvatarCommand(Guid TargetUserId) : ICommand;
