using Core.Application.Common.Cqrs;
using Core.Domain.Identity;

namespace Core.Application.Features.Account.Queries.GetMyProfile;

public sealed record GetMyProfileQuery : IQuery<GetMyProfileResponse>, IAllowDuringEmailVerification;

public sealed record GetMyProfileResponse(
    string FirstName,
    string LastName,
    string? Email,
    string Birthday,
    string PhoneNumber,
    string Address,
    string Postcode,
    string City,
    string Country,
    string Img,
    Gender? Gender);
