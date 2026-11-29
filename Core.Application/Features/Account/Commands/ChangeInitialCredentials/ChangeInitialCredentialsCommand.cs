using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Account.Commands.ChangeInitialCredentials;

public sealed record ChangeInitialCredentialsCommand(
    string NewEmail,
    string NewUsername,
    string CurrentPassword,
    string NewPassword) : ICommand, IAllowDuringCredentialsChange;
