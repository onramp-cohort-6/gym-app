using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Account.Commands.RegenerateRecoveryCodes;

public sealed record RegenerateRecoveryCodesCommand(string? Password, string? TotpCode) : ICommand<RegenerateRecoveryCodesResponse>, IForbiddenInSupportSession;

public sealed record RegenerateRecoveryCodesResponse(IReadOnlyList<string> RecoveryCodes);
