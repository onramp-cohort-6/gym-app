using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Account.Commands.DeactivateAccount;

public sealed record DeactivateAccountCommand : ICommand, IRequireVerifiedEmail, IForbiddenInSupportSession;
