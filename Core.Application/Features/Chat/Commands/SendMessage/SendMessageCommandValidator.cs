using FluentValidation;
using Core.Domain.Chat;

namespace Core.Application.Features.Chat.Commands.SendMessage;

public sealed class SendMessageCommandValidator : AbstractValidator<SendMessageCommand>
{
    public SendMessageCommandValidator()
    {
        RuleFor(x => x.Message.Body)
            .Must(body => !string.IsNullOrWhiteSpace(body)).WithMessage("A message cannot be empty.")
            .Must(body => body is null || body.Trim().Length <= Message.BodyMaxLength)
            .WithMessage($"A message must be at most {Message.BodyMaxLength} characters.")
            .OverridePropertyName("Body");
    }
}
