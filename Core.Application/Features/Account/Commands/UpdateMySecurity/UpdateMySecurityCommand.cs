using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Account.Commands.UpdateMySecurity;

public sealed record UpdateMySecurityCommand(
    string CurrentPassword,
    string NewPassword,
    string ConfirmNewPassword) : ICommand, IRequireVerifiedEmail, IAllowDuringPasswordChange, IForbiddenInSupportSession;
