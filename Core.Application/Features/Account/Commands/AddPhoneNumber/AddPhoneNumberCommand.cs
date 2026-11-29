using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Account.Commands.AddPhoneNumber;

public sealed record AddPhoneNumberCommand(
    string? Name,
    string? DialCode,
    string Number) : ICommand<Guid>;
