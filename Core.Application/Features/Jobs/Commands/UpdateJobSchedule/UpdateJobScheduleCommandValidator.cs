using FluentValidation;

namespace Core.Application.Features.Jobs.Commands.UpdateJobSchedule;

public sealed class UpdateJobScheduleCommandValidator : AbstractValidator<UpdateJobScheduleCommand>
{
    public UpdateJobScheduleCommandValidator()
    {
        RuleFor(x => x.Key).NotEmpty().MaximumLength(100);
        RuleFor(x => x.CronExpression).NotEmpty().MaximumLength(100);
        RuleFor(x => x.TimeZoneId).NotEmpty().MaximumLength(100);

    }
}
