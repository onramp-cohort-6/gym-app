using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Account.Commands.AddAddress;

public sealed record AddAddressCommand(
    string? Label,
    string Street,
    string? Floor,
    string City,
    string PostalCode,
    string Country) : ICommand<Guid>;
