using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Phone;

namespace Core.Application.Features.Account.Commands.DeletePhoneNumber;

public sealed class DeletePhoneNumberCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository) : IRequestHandler<DeletePhoneNumberCommand, Result>
{
    public async Task<Result> Handle(DeletePhoneNumberCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);

        var user = await userRepository.GetByIdWithRoleAndProfileCollectionsAsync(callerResult.Value!.UserId, cancellationToken);
        if (user is null)
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));

        var phoneNumber = user.PhoneNumbers.FirstOrDefault(p => p.Id == request.PhoneNumberId);
        if (phoneNumber is null)
            return Result.Failure(Error.NotFound("PhoneNumber.NotFound", "Phone number not found."));

        if (PhoneNumberRules.LockedByMfa(user, phoneNumber) is { } locked)
            return Result.Failure(locked);

        user.PhoneNumbers.Remove(phoneNumber);
        await userRepository.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
