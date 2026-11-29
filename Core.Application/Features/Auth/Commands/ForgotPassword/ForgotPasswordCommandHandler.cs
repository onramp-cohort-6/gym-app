using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Email;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.Auth.Commands.ForgotPassword;

public sealed class ForgotPasswordCommandHandler(
    IUserRepository userRepository,
    IPasswordResetCodeIssuer codeIssuer,
    ILogger<ForgotPasswordCommandHandler> logger) : IRequestHandler<ForgotPasswordCommand, Result>
{
    public async Task<Result> Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await FindAsync(userRepository, request.Identifier!, cancellationToken);

        // Same answer for "no such account", "deactivated", "no email" and "sent": nothing here
        // tells the caller whether the account exists. The reason is only in the server log.
        if (user is null || user.IsDeleted || !user.IsActive || string.IsNullOrWhiteSpace(user.Email))
        {
            logger.LogInformation("Password reset requested for an unknown, inactive or email-less account");
            return Result.Success();
        }

        var issued = await codeIssuer.IssueAsync(user, cancellationToken);
        if (!issued.IsSuccess)
            logger.LogInformation("Password reset code not sent — UserId={UserId} Code={Code}", user.Id, issued.Error.Code);

        return Result.Success();
    }

    /// <summary>Sign-in identifier rule: containing '@' means an email, anything else a username.</summary>
    internal static Task<User?> FindAsync(IUserRepository users, string identifier, CancellationToken cancellationToken)
    {
        var trimmed = identifier.Trim();
        return trimmed.Contains('@')
            ? users.GetByEmailWithRoleAsync(trimmed, cancellationToken)
            : users.GetByUsernameWithRoleAsync(UsernameRules.Normalize(trimmed), cancellationToken);
    }
}
