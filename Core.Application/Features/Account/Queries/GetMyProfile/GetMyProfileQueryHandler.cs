using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Account.Queries.GetMyProfile;

public sealed class GetMyProfileQueryHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository) : IRequestHandler<GetMyProfileQuery, Result<GetMyProfileResponse>>
{
    public async Task<Result<GetMyProfileResponse>> Handle(GetMyProfileQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<GetMyProfileResponse>.Failure(callerResult.Error);

        var user = await userRepository.GetByIdWithRoleAndProfileCollectionsAsync(callerResult.Value!.UserId, cancellationToken);
        if (user is null)
            return Result<GetMyProfileResponse>.Failure(Error.NotFound("User.NotFound", "User not found."));

        var primaryAddress = user.Addresses.FirstOrDefault();
        var primaryPhone = user.PhoneNumbers.FirstOrDefault();

        return Result<GetMyProfileResponse>.Success(new GetMyProfileResponse(
            FirstName:   user.FirstName   ?? string.Empty,
            LastName:    user.LastName    ?? string.Empty,
            Email:       user.Email,
            Birthday:    user.DateOfBirth ?? string.Empty,
            PhoneNumber: primaryPhone?.Number ?? string.Empty,
            Address:     primaryAddress?.Street  ?? string.Empty,
            Postcode:    primaryAddress?.PostalCode ?? string.Empty,
            City:        primaryAddress?.City    ?? string.Empty,
            Country:     primaryAddress?.Country ?? string.Empty,
            Img:         user.ProfilePicUrl ?? string.Empty,
            Gender:      user.Gender));
    }
}
