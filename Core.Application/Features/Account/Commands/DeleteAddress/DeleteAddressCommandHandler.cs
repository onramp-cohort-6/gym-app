using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Account.Commands.DeleteAddress;

public sealed class DeleteAddressCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository) : IRequestHandler<DeleteAddressCommand, Result>
{
    public async Task<Result> Handle(DeleteAddressCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);

        var user = await userRepository.GetByIdWithRoleAndProfileCollectionsAsync(callerResult.Value!.UserId, cancellationToken);
        if (user is null)
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));

        var address = user.Addresses.FirstOrDefault(a => a.Id == request.AddressId);
        if (address is null)
            return Result.Failure(Error.NotFound("Address.NotFound", "Address not found."));

        user.Addresses.Remove(address);
        await userRepository.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
