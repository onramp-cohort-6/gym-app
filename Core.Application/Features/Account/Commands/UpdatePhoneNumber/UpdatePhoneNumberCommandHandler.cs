using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Account.Commands.UpdatePhoneNumber;

public sealed class UpdatePhoneNumberCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository) : IRequestHandler<UpdatePhoneNumberCommand, Result>
{
    public async Task<Result> Handle(UpdatePhoneNumberCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);

        var user = await userRepository.GetByIdWithRoleAndProfileCollectionsAsync(callerResult.Value!.UserId, cancellationToken);
        if (user is null)
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));

        // Scoped to the caller's own phone numbers only — a phone number belonging to another
        // user simply won't be found in this collection, so there's no separate ownership
        // check to write; the lookup itself is the scoping.
        var phoneNumber = user.PhoneNumbers.FirstOrDefault(p => p.Id == request.PhoneNumberId);
        if (phoneNumber is null)
            return Result.Failure(Error.NotFound("PhoneNumber.NotFound", "Phone number not found."));

        if (request.Name is not null) phoneNumber.Name = request.Name;
        if (request.DialCode is not null) phoneNumber.DialCode = request.DialCode;
        if (request.Number is not null) phoneNumber.Number = request.Number;

        await userRepository.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
