using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Users.Queries.GetUsers;

[RequiresFeature(FeatureRegistry.Keys.Users)]
public sealed record GetUsersQuery(
    Guid? WorkspaceId = null,
    int Page = 1,
    int PageSize = 50) : IQuery<PagedUsersResponse>;

public sealed record PagedUsersResponse(
    List<UserResponse> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

public sealed record UserResponse(
    Guid Id,
    string? Email,
    string? FirstName,
    string? LastName,
    Guid RoleId,
    int RoleLevel,
    Guid? WorkspaceId,
    bool IsActive,
    bool IsDeleted,
    bool IsPlatformAdmin,
    int WorkspaceCount,
    string? ProfilePicUrl,
    string? Username,
    string? DateOfBirth,
    List<AddressResponse> Addresses,
    List<SocialLinkResponse> SocialLinks,
    List<PhoneNumberResponse> PhoneNumbers);

public sealed record AddressResponse(
    Guid Id,
    string? Label,
    string Street,
    string? Floor,
    string City,
    string PostalCode,
    string Country);

public sealed record SocialLinkResponse(
    Guid Id,
    string Name,
    string Link);

public sealed record PhoneNumberResponse(
    Guid Id,
    string? Name,
    string? DialCode,
    string Number);
