using Core.Application.Common.Cqrs;
using Core.Domain.Identity;

namespace Core.Application.Features.Account.Commands.UpdateMyProfile;

public sealed record UpdateMyProfileCommand(
    string? FirstName,
    string? LastName,
    string? Birthday,
    string? PhoneNumber,
    string? Address,
    string? Postcode,
    string? City,
    string? Country,
    Gender? Gender = null) : ICommand;
