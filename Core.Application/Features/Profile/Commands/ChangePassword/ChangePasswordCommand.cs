using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Profile.Commands.ChangePassword;

public sealed record ChangePasswordCommand(
    string CurrentPassword,
    string NewPassword) : ICommand, IAllowDuringPasswordChange, IForbiddenInSupportSession;
