using FluentValidation;
using Core.Domain.CheckIns;

namespace Core.Application.Features.CheckIn.Commands.CorrectCheckIn;

public sealed class CorrectCheckInCommandValidator : AbstractValidator<CorrectCheckInCommand>
{
    public CorrectCheckInCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Reason)
            .Must(reason => !string.IsNullOrWhiteSpace(reason)).WithMessage("Give a reason.")
            .Must(reason => reason is null || reason.Trim().Length <= Core.Domain.CheckIns.CheckIn.CorrectionReasonMaxLength)
            .WithMessage($"The reason must be at most {Core.Domain.CheckIns.CheckIn.CorrectionReasonMaxLength} characters.");
    }
}
