using FluentValidation;
using Core.Domain.Notifications;

namespace Core.Application.Features.Notifications.Commands.SendNotification;

public sealed class SendNotificationCommandValidator : AbstractValidator<SendNotificationCommand>
{
    public SendNotificationCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Body).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.Link)
            .MaximumLength(500)
            .Must(Core.Application.Common.Validation.SafeLink.IsSafe)
            .WithMessage("Link must be an http(s) address or a relative path.");
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Channels)
            .Must(c => c != NotificationChannel.None)
            .WithMessage("At least one channel must be selected.");
        RuleFor(x => x.Targeting).NotNull();
        RuleFor(x => x.Targeting.Scope).IsInEnum().When(x => x.Targeting is not null);
        RuleFor(x => x.Targeting.WorkspaceIds)
            .NotEmpty()
            .WithMessage("WorkspaceIds must not be empty when scope is ByWorkspace.")
            .When(x => x.Targeting?.Scope == TargetScope.ByWorkspace);
        RuleFor(x => x.Targeting.UserIds)
            .NotEmpty()
            .WithMessage("UserIds must not be empty when scope is ByUser.")
            .When(x => x.Targeting?.Scope == TargetScope.ByUser);
        RuleFor(x => x.ExpiresAt)
            .Must((cmd, exp) => exp == null || exp > cmd.ScheduledAt.GetValueOrDefault(DateTimeOffset.UtcNow))
            .WithMessage("ExpiresAt must be after ScheduledAt (or now if not scheduled).")
            .When(x => x.ExpiresAt.HasValue);
    }
}
