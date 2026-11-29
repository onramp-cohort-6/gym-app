using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Account.Commands.DeletePhoneNumber;

public sealed record DeletePhoneNumberCommand(Guid PhoneNumberId) : ICommand;
