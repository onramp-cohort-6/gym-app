using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Account.Queries.GetMyPhoneNumbers;

public sealed class GetMyPhoneNumbersQueryHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository) : IRequestHandler<GetMyPhoneNumbersQuery, Result<IReadOnlyList<PhoneNumberResponse>>>
{
    public async Task<Result<IReadOnlyList<PhoneNumberResponse>>> Handle(GetMyPhoneNumbersQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<IReadOnlyList<PhoneNumberResponse>>.Failure(callerResult.Error);

        var user = await userRepository.GetByIdWithRoleAndProfileCollectionsAsync(callerResult.Value!.UserId, cancellationToken);
        if (user is null)
            return Result<IReadOnlyList<PhoneNumberResponse>>.Failure(Error.NotFound("User.NotFound", "User not found."));

        IReadOnlyList<PhoneNumberResponse> response = user.PhoneNumbers
            .Select(p => new PhoneNumberResponse(p.Id, p.Name, p.DialCode, p.Number, p.IsVerified))
            .ToList();

        return Result<IReadOnlyList<PhoneNumberResponse>>.Success(response);
    }
}
