using Core.Application.Common.Cqrs;
using Core.Domain.Identity;

namespace Core.Application.Features.Account.Commands.DisableMfa;

public sealed record DisableMfaCommand(MfaChannel Channel, string? Password, string? Code) : ICommand, IForbiddenInSupportSession;
