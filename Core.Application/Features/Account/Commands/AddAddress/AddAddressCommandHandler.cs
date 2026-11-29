using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.Account.Commands.AddAddress;

public sealed class AddAddressCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository) : IRequestHandler<AddAddressCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(AddAddressCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<Guid>.Failure(callerResult.Error);

        var user = await userRepository.GetByIdWithRoleAndProfileCollectionsAsync(callerResult.Value!.UserId, cancellationToken);
        if (user is null)
            return Result<Guid>.Failure(Error.NotFound("User.NotFound", "User not found."));

        var address = new Address
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Label = request.Label,
            Street = request.Street,
            Floor = request.Floor,
            City = request.City,
            PostalCode = request.PostalCode,
            Country = request.Country
        };

        user.Addresses.Add(address);
        await userRepository.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(address.Id);
    }
}
