using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Profile.Commands.ChangeEmail;

public sealed record ChangeEmailCommand(
    string NewEmail,
    string Password) : ICommand, IForbiddenInSupportSession;
