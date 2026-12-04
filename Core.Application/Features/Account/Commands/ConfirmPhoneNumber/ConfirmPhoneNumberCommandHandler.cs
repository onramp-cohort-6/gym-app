using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Phone;
using Core.Domain.Identity;

namespace Core.Application.Features.Account.Commands.ConfirmPhoneNumber;

public sealed class ConfirmPhoneNumberCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    ITokenHasher tokenHasher,
    IPhoneVerificationCodeRepository codes,
    IActivityLogService activityLogService,
    ILogger<ConfirmPhoneNumberCommandHandler> logger) : IRequestHandler<ConfirmPhoneNumberCommand, Result>
{
    public async Task<Result> Handle(ConfirmPhoneNumberCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var user = await userRepository.GetByIdWithRoleAndProfileCollectionsAsync(caller.UserId, cancellationToken);
        if (user is null)
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));

        var phone = user.PhoneNumbers.FirstOrDefault(p => p.Id == request.PhoneNumberId);
        if (phone is null)
            return Result.Failure(Error.NotFound("PhoneNumber.NotFound", "Phone number not found."));

        if (phone.IsVerified)
            return Result.Success();

        var invalid = Error.Unauthorized("Phone.InvalidCode", "That code is invalid or has expired. Request a new one.");

        var latest = await codes.GetLatestForPhoneAsync(phone.Id, cancellationToken);
        if (latest is null || latest.IsConsumed || latest.IsExpired)
            return Result.Failure(invalid);

        // Spend a guess first, atomically, then compare: parallel guesses cannot share one counted attempt.
        if (!await codes.TryReserveAttemptAsync(latest.Id, PhoneVerificationCode.MaxCodeAttempts, cancellationToken))
            return Result.Failure(invalid);

        var expected = tokenHasher.Hash(PhoneVerificationCodeIssuer.CodeKey(phone.Id, request.Code ?? string.Empty));
        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(latest.CodeHash)))
        {
            logger.LogWarning("Phone code rejected — UserId={UserId}", caller.UserId);
            await codes.BurnIfExhaustedAsync(latest.Id, PhoneVerificationCode.MaxCodeAttempts, cancellationToken);
            return Result.Failure(invalid);
        }

        // Right code: spend it atomically. A parallel submission of the same code loses here.
        if (!await codes.TryConsumeAsync(latest.Id, cancellationToken))
            return Result.Failure(invalid);

        phone.IsVerified = true;
        phone.VerifiedAt = DateTimeOffset.UtcNow;
        await codes.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: caller.WorkspaceId,
            entityType: "User",
            entityId: caller.UserId,
            action: "PhoneVerified",
            metadata: JsonSerializer.Serialize(new { phoneNumberId = phone.Id }),
            cancellationToken: cancellationToken);

        logger.LogInformation("Phone number confirmed — UserId={UserId}", caller.UserId);
        return Result.Success();
    }
}
