using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Features.Ai.Contracts;
using Core.Domain.Ai;
using Core.Domain.Notifications;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Core.Application.Features.Ai.Assistant;

/// <summary><c>POST /assistant/escalations/{id}/answer</c>: staff answer the member in the conversation.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymAiAssistant)]
public sealed record AnswerEscalationCommand(Guid Id, string Content) : ICommand<EscalationAnsweredDto>;

public sealed class AnswerEscalationCommandValidator : AbstractValidator<AnswerEscalationCommand>
{
    public AnswerEscalationCommandValidator()
    {
        RuleFor(x => x.Content).NotEmpty().MaximumLength(EscalationDrafting.AnswerMaxLength);
    }
}

public sealed class AnswerEscalationCommandHandler(
    ICallerContextService callerContextService,
    IAssistantRepository repository,
    IGymNotifier notifier,
    IActivityLogService activityLog,
    ILogger<AnswerEscalationCommandHandler> logger)
    : IRequestHandler<AnswerEscalationCommand, Result<EscalationAnsweredDto>>
{
    public async Task<Result<EscalationAnsweredDto>> Handle(AnswerEscalationCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<EscalationAnsweredDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var escalation = await repository.GetEscalationForStaffAsync(request.Id, cancellationToken);
        if (escalation is null)
            return Result<EscalationAnsweredDto>.Failure(AssistantErrors.EscalationNotFound);

        var message = new AssistantMessage
        {
            Id = Guid.NewGuid(), WorkspaceId = caller.WorkspaceId, ConversationId = escalation.ConversationId,
            Role = AssistantMessageRole.Staff, Content = request.Content.Trim(), CreatedAt = DateTimeOffset.UtcNow,
        };
        // One conditional update decides: an answer racing another answer or a close has exactly one winner.
        if (!await repository.TryAnswerAsync(escalation.Id, escalation.ConversationId, caller.UserId, message, cancellationToken))
            return Result<EscalationAnsweredDto>.Failure(AssistantErrors.EscalationNotOpen);

        // The answer is saved: nothing below may turn it into an error for staff.
        try
        {
            await activityLog.LogAsync(caller.UserId, caller.WorkspaceId, "Escalation", escalation.Id, "Answered", cancellationToken: CancellationToken.None);
            await notifier.NotifyAsync(new GymNotification(
                caller.WorkspaceId, [escalation.MemberId], NotificationType.Info, "The gym answered your question",
                "A staff member replied to the question you sent from the assistant.", "AssistantConversation", escalation.ConversationId),
                CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Escalation {EscalationId} was answered but the log or the member notice failed", escalation.Id);
        }

        return Result<EscalationAnsweredDto>.Success(new EscalationAnsweredDto(escalation.Id, EscalationStatus.Answered, message.Id));
    }
}
