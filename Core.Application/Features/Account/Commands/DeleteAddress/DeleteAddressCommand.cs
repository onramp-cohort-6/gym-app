using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Account.Commands.DeleteAddress;

public sealed record DeleteAddressCommand(Guid AddressId) : ICommand;
