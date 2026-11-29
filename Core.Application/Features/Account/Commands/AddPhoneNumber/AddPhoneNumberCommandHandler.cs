using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.Account.Commands.AddPhoneNumber;

public sealed class AddPhoneNumberCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository) : IRequestHandler<AddPhoneNumberCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(AddPhoneNumberCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<Guid>.Failure(callerResult.Error);

        var user = await userRepository.GetByIdWithRoleAndProfileCollectionsAsync(callerResult.Value!.UserId, cancellationToken);
        if (user is null)
            return Result<Guid>.Failure(Error.NotFound("User.NotFound", "User not found."));

        var phoneNumber = new PhoneNumber
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Name = request.Name,
            DialCode = request.DialCode,
            Number = request.Number
        };

        user.PhoneNumbers.Add(phoneNumber);
        await userRepository.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(phoneNumber.Id);
    }
}
