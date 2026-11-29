using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Account.Queries.GetMyAddresses;

public sealed class GetMyAddressesQueryHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository) : IRequestHandler<GetMyAddressesQuery, Result<IReadOnlyList<AddressResponse>>>
{
    public async Task<Result<IReadOnlyList<AddressResponse>>> Handle(GetMyAddressesQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<IReadOnlyList<AddressResponse>>.Failure(callerResult.Error);

        var user = await userRepository.GetByIdWithRoleAndProfileCollectionsAsync(callerResult.Value!.UserId, cancellationToken);
        if (user is null)
            return Result<IReadOnlyList<AddressResponse>>.Failure(Error.NotFound("User.NotFound", "User not found."));

        IReadOnlyList<AddressResponse> response = user.Addresses
            .Select(a => new AddressResponse(a.Id, a.Label, a.Street, a.Floor, a.City, a.PostalCode, a.Country))
            .ToList();

        return Result<IReadOnlyList<AddressResponse>>.Success(response);
    }
}
