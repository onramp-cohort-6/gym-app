using System.Text.Json;
using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Features.Ai.Contracts;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Core.Application.Features.Ai.Assistant;

/// <summary><c>POST /assistant/escalations/{id}/close</c>: staff close it without answering.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymAiAssistant)]
public sealed record CloseEscalationCommand(Guid Id, string? Reason) : ICommand<EscalationClosedDto>;

public sealed class CloseEscalationCommandValidator : AbstractValidator<CloseEscalationCommand>
{
    public const int ReasonMaxLength = 200;

    public CloseEscalationCommandValidator()
    {
        RuleFor(x => x.Reason).MaximumLength(ReasonMaxLength);
    }
}

/// <summary>The reason is not a column: it goes to the activity log only. The member is not notified.</summary>
public sealed class CloseEscalationCommandHandler(
    ICallerContextService callerContextService,
    IAssistantRepository repository,
    IActivityLogService activityLog,
    ILogger<CloseEscalationCommandHandler> logger)
    : IRequestHandler<CloseEscalationCommand, Result<EscalationClosedDto>>
{
    public async Task<Result<EscalationClosedDto>> Handle(CloseEscalationCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<EscalationClosedDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var escalation = await repository.GetEscalationForStaffAsync(request.Id, cancellationToken);
        if (escalation is null)
            return Result<EscalationClosedDto>.Failure(AssistantErrors.EscalationNotFound);

        if (!await repository.TryCloseAsync(escalation.Id, escalation.ConversationId, caller.UserId, cancellationToken))
            return Result<EscalationClosedDto>.Failure(AssistantErrors.EscalationNotOpen);

        try
        {
            var reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim();
            await activityLog.LogAsync(
                caller.UserId, caller.WorkspaceId, "Escalation", escalation.Id, "Closed",
                reason is null ? null : JsonSerializer.Serialize(new { reason }), CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Escalation {EscalationId} was closed but the log failed", escalation.Id);
        }

        return Result<EscalationClosedDto>.Success(new EscalationClosedDto(escalation.Id, EscalationStatus.Closed));
    }
}
