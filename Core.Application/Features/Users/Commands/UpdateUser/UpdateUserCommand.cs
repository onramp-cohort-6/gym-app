using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Users.Commands.UpdateUser;

[RequiresFeature(FeatureRegistry.Keys.Users)]
public sealed record UpdateUserCommand(
    Guid UserId,
    string? FirstName,
    string? LastName,
    Guid? RoleId,
    Guid? WorkspaceId,
    string? ProfilePicUrl,
    bool? IsActive,
    string? Username,
    string? DateOfBirth,
    List<AddressDto>? Addresses,
    List<SocialLinkDto>? SocialLinks,
    List<PhoneNumberDto>? PhoneNumbers) : ICommand;

public sealed record AddressDto(
    string Id,
    string? Label,
    string Street,
    string? Floor,
    string City,
    string PostalCode,
    string Country);

public sealed record SocialLinkDto(
    string Id,
    string Name,
    string Link);

public sealed record PhoneNumberDto(
    string Id,
    string? Name,
    string? DialCode,
    string Number);
