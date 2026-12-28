using FluentValidation;
using Core.Domain.Chat;

namespace Core.Application.Features.Chat.Commands.SendPartnerRequest;

public sealed class SendPartnerRequestCommandValidator : AbstractValidator<SendPartnerRequestCommand>
{
    public SendPartnerRequestCommandValidator()
    {
        RuleFor(x => x.Request.TargetUserId).NotEmpty().OverridePropertyName("TargetUserId");
        RuleFor(x => x.Request.Message)
            .Must(message => message is null || message.Trim().Length <= TrainTogetherRequest.MessageMaxLength)
            .WithMessage($"A message must be at most {TrainTogetherRequest.MessageMaxLength} characters.")
            .OverridePropertyName("Message");
        RuleFor(x => x.Request.SuggestedTime)
            .Must(time => time is null || time > DateTimeOffset.UtcNow)
            .WithMessage("The suggested time must be in the future.")
            .OverridePropertyName("SuggestedTime");
    }
}
