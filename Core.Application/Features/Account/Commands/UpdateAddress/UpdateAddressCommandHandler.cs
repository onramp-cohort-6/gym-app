using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Account.Commands.UpdateAddress;

public sealed class UpdateAddressCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository) : IRequestHandler<UpdateAddressCommand, Result>
{
    public async Task<Result> Handle(UpdateAddressCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);

        var user = await userRepository.GetByIdWithRoleAndProfileCollectionsAsync(callerResult.Value!.UserId, cancellationToken);
        if (user is null)
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));

        // Scoped to the caller's own addresses only — an address belonging to another
        // user simply won't be found in this collection, so there's no separate ownership
        // check to write; the lookup itself is the scoping.
        var address = user.Addresses.FirstOrDefault(a => a.Id == request.AddressId);
        if (address is null)
            return Result.Failure(Error.NotFound("Address.NotFound", "Address not found."));

        if (request.Label is not null) address.Label = request.Label;
        if (request.Street is not null) address.Street = request.Street;
        if (request.Floor is not null) address.Floor = request.Floor;
        if (request.City is not null) address.City = request.City;
        if (request.PostalCode is not null) address.PostalCode = request.PostalCode;
        if (request.Country is not null) address.Country = request.Country;

        await userRepository.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
