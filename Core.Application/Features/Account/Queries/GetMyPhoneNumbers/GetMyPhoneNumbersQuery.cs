using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Account.Queries.GetMyPhoneNumbers;

public sealed record GetMyPhoneNumbersQuery : IQuery<IReadOnlyList<PhoneNumberResponse>>;

public sealed record PhoneNumberResponse(
    Guid Id,
    string? Name,
    string? DialCode,
    string Number,
    bool IsVerified = false);
