using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Phone;

namespace Core.Application.Features.Account.Commands.SendPhoneVerificationCode;

public sealed class SendPhoneVerificationCodeCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IPhoneVerificationCodeIssuer issuer) : IRequestHandler<SendPhoneVerificationCodeCommand, Result>
{
    public async Task<Result> Handle(SendPhoneVerificationCodeCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);

        var user = await userRepository.GetByIdWithRoleAndProfileCollectionsAsync(callerResult.Value!.UserId, cancellationToken);
        if (user is null)
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));

        // Looked up in the caller's own collection: another user's number is simply not found.
        var phone = user.PhoneNumbers.FirstOrDefault(p => p.Id == request.PhoneNumberId);
        if (phone is null)
            return Result.Failure(Error.NotFound("PhoneNumber.NotFound", "Phone number not found."));

        if (phone.IsVerified)
            return Result.Failure(Error.Conflict("Phone.AlreadyVerified", "This number is already confirmed."));

        return await issuer.IssueAsync(user.Id, phone, cancellationToken);
    }
}
