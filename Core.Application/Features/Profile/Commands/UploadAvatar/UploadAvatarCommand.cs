using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Profile.Commands.UploadAvatar;

public sealed record UploadAvatarCommand(
    Guid TargetUserId,
    Stream FileStream,
    string ContentType,
    long FileLength) : ICommand<string>;
