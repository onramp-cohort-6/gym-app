using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Phone;
using Core.Domain.Identity;

namespace Core.Application.Features.Account.Commands.UpdateMyProfile;

public sealed class UpdateMyProfileCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IPhoneVerificationCodeRepository phoneVerificationCodes) : IRequestHandler<UpdateMyProfileCommand, Result>
{
    public async Task<Result> Handle(UpdateMyProfileCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);

        var user = await userRepository.GetByIdWithRoleAndProfileCollectionsAsync(callerResult.Value!.UserId, cancellationToken);
        if (user is null)
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));

        if (request.FirstName   is not null) user.FirstName   = request.FirstName;
        if (request.LastName    is not null) user.LastName    = request.LastName;
        if (request.Birthday    is not null) user.DateOfBirth = request.Birthday;
        if (request.Gender      is not null) user.Gender      = request.Gender;

        if (request.PhoneNumber is not null)
        {
            var primaryPhone = user.PhoneNumbers.FirstOrDefault();
            if (primaryPhone is null)
            {
                user.PhoneNumbers.Add(new PhoneNumber
                {
                    Id = Guid.NewGuid(),
                    UserId = user.Id,
                    Number = request.PhoneNumber
                });
            }
            else if (primaryPhone.Number != request.PhoneNumber)
            {
                // Same rules as the phone-numbers endpoints: locked while phone MFA uses it, and a new number is unconfirmed.
                if (PhoneNumberRules.LockedByMfa(user, primaryPhone) is { } locked)
                    return Result.Failure(locked);

                primaryPhone.Number = request.PhoneNumber;
                PhoneNumberRules.ClearVerification(primaryPhone);
                await phoneVerificationCodes.ConsumeOpenForPhoneAsync(primaryPhone.Id, cancellationToken);
            }
        }

        var hasAddressField = request.Address  is not null
                           || request.Postcode is not null
                           || request.City     is not null
                           || request.Country  is not null;

        if (hasAddressField)
        {
            var primary = user.Addresses.FirstOrDefault();
            if (primary is null)
            {
                primary = new Address
                {
                    Id     = Guid.NewGuid(),
                    UserId = user.Id,
                    Street      = request.Address  ?? string.Empty,
                    PostalCode  = request.Postcode ?? string.Empty,
                    City        = request.City     ?? string.Empty,
                    Country     = request.Country  ?? string.Empty
                };
                user.Addresses.Add(primary);
            }
            else
            {
                if (request.Address  is not null) primary.Street     = request.Address;
                if (request.Postcode is not null) primary.PostalCode = request.Postcode;
                if (request.City     is not null) primary.City       = request.City;
                if (request.Country  is not null) primary.Country    = request.Country;
            }
        }

        await userRepository.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
