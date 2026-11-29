using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Email;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Account.Commands.ResendEmailVerification;

public sealed class ResendEmailVerificationCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IVerificationCodeIssuer codeIssuer,
    ILogger<ResendEmailVerificationCommandHandler> logger) : IRequestHandler<ResendEmailVerificationCommand, Result>
{
    public async Task<Result> Handle(ResendEmailVerificationCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (caller.EmailVerified)
            return Result.Success();

        var user = await userRepository.GetByIdAsync(caller.UserId, cancellationToken);
        if (user is null)
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));

        var issued = await codeIssuer.IssueAsync(user, enforceCooldown: true, cancellationToken);
        if (issued.IsSuccess)
            logger.LogInformation("Verification code resent — UserId={UserId}", caller.UserId);
        return issued;
    }
}
