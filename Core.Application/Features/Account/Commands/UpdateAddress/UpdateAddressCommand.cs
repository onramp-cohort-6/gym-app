using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Account.Commands.UpdateAddress;

public sealed record UpdateAddressCommand(
    Guid AddressId,
    string? Label,
    string? Street,
    string? Floor,
    string? City,
    string? PostalCode,
    string? Country) : ICommand;
