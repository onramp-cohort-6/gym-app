using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Account.Queries.GetMyAddresses;

public sealed record GetMyAddressesQuery : IQuery<IReadOnlyList<AddressResponse>>;

public sealed record AddressResponse(
    Guid Id,
    string? Label,
    string Street,
    string? Floor,
    string City,
    string PostalCode,
    string Country);
