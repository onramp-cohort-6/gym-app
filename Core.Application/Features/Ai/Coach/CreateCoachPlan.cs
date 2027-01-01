using System.Diagnostics;
using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Ai.Chat;
using Core.Application.Features.Ai.Contracts;
using Core.Application.Features.Gyms.MyProfile;
using Core.Domain.Ai;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Core.Application.Features.Ai.Coach;

/// <summary><c>POST /coach/plans</c>: a draft week plan made by the AI coach from this gym's own sessions.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymAiCoach)]
public sealed record CreateCoachPlanCommand(CreateCoachPlanRequest Plan) : ICommand<CoachPlanDto>;

public sealed class CreateCoachPlanCommandValidator : AbstractValidator<CreateCoachPlanCommand>
{
    public const int MaxSlots = 21;

    public CreateCoachPlanCommandValidator()
    {
        RuleFor(x => x.Plan.Goal).NotEmpty().MaximumLength(CoachPlan.GoalMaxLength);
        RuleFor(x => x.Plan.Notes).MaximumLength(CoachPlan.GoalMaxLength);
        RuleFor(x => x.Plan.ExperienceLevel).IsInEnum();
        RuleFor(x => x.Plan.PreferredTimes).NotNull().Must(t => t.Count <= MaxSlots).WithMessage($"At most {MaxSlots} preferred times.");
        RuleForEach(x => x.Plan.PreferredTimes).Must(t => t.From < t.To).WithMessage("A preferred time must start before it ends.");
    }
}

/// <summary>
/// The model works through three tools (<c>list_services</c>, <c>list_sessions</c>, <c>get_my_profile</c>, at most four calls in
/// all) that read only this gym. What it answers is checked, not trusted: a pick counts only if the session was one the tools
/// showed it, so a plan can never hold another gym's service or an invented session. With no valid pick the answer is 422
/// <c>Coach.NoMatchingSessions</c> and nothing is saved. The call is logged with its summed cost, also a failed one.
/// </summary>
public sealed class CreateCoachPlanCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IGymServiceRepository serviceRepository,
    IMemberProfileRepository profileRepository,
    IGymTimeZoneProvider timeZoneProvider,
    ICoachPlanRepository planRepository,
    IChatModelClient chat,
    IAiUsageWriter usage,
    ILogger<CreateCoachPlanCommandHandler> logger)
    : IRequestHandler<CreateCoachPlanCommand, Result<CoachPlanDto>>
{
    public async Task<Result<CoachPlanDto>> Handle(CreateCoachPlanCommand request, CancellationToken cancellationToken)
    {
        var access = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!access.IsSuccess)
            return Result<CoachPlanDto>.Failure(access.Error);
        var membership = access.Value!;
        var gymId = membership.WorkspaceId;

        if (!chat.IsAvailable)
            return Result<CoachPlanDto>.Failure(CoachErrors.Unavailable);

        // Session times are gym-local, so the gym must have a zone.
        var zone = await timeZoneProvider.GetAsync(gymId, cancellationToken);
        if (!zone.IsSuccess)
            return Result<CoachPlanDto>.Failure(zone.Error);

        var now = DateTimeOffset.UtcNow;
        var services = await serviceRepository.ListAsync(
            new ServiceListFilter(false, null, null, null, null, CoachPlanning.MaxListedServices), cancellationToken);
        var toolbox = new CoachToolbox(
            services,
            async (at, ct) => await serviceRepository.ListUpcomingSessionsAsync(services.Select(s => s.Id).ToList(), at, ct),
            ct => profileRepository.GetAsync(membership.Id, ct),
            zone.Value!, now);

        var plan = request.Plan;
        var watch = Stopwatch.StartNew();
        var run = await ChatToolRunner.RunAsync(
            chat, CoachPlanning.PlanRequest(plan), toolbox.RunAsync, CoachPlanning.MaxToolCalls, cancellationToken);
        await usage.AddAsync(
            gymId, membership.UserId, AiUsageFeature.Coach, chat.Model, run.PromptTokens, run.CompletionTokens, run.CostUsd,
            (int)watch.ElapsedMilliseconds, run.IsSuccess);

        if (!run.IsSuccess)
        {
            logger.LogWarning("Coach model call failed for gym {WorkspaceId}: {Error}", gymId, run.Final.Error);
            return Result<CoachPlanDto>.Failure(
                run.Final.Failure == ChatFailure.RateLimited ? CoachErrors.RateLimited : CoachErrors.Unavailable);
        }

        var answer = CoachPlanning.ParseAnswer(run.Final.Content);
        if (answer is null)
        {
            logger.LogWarning("Coach answer for gym {WorkspaceId} was not a plan", gymId);
            return Result<CoachPlanDto>.Failure(CoachErrors.Unavailable);
        }

        // Only sessions the tools showed the model, each at most once, soonest first.
        var picks = answer.Picks
            .DistinctBy(p => p.SessionId)
            .Where(p => toolbox.SeenSessions.ContainsKey(p.SessionId))
            .Select(p => (Pick: p, Session: toolbox.SeenSessions[p.SessionId]))
            .OrderBy(x => x.Session.StartsAt)
            .Take(CoachPlanning.MaxItems)
            .ToList();
        if (picks.Count == 0)
            return Result<CoachPlanDto>.Failure(CoachErrors.NoMatchingSessions);

        var coachPlan = new CoachPlan
        {
            Id = Guid.NewGuid(),
            WorkspaceId = gymId,
            UserId = membership.UserId,
            Goal = plan.Goal.Trim(),
            Summary = CoachPlanning.Truncate(answer.Summary, CoachPlan.SummaryMaxLength),
            Status = CoachPlanState.Draft,
        };
        var items = picks.Select((x, i) => new CoachPlanItem
        {
            Id = Guid.NewGuid(),
            WorkspaceId = gymId,
            PlanId = coachPlan.Id,
            SortOrder = i,
            ServiceId = x.Session.ServiceId,
            SessionId = x.Session.SessionId,
            Note = CoachPlanning.Truncate(
                string.IsNullOrWhiteSpace(x.Pick.Note) ? toolbox.ServicesById[x.Session.ServiceId].Name : x.Pick.Note.Trim(),
                CoachPlanItem.NoteMaxLength),
        }).ToList();
        await planRepository.AddAsync(coachPlan, items, cancellationToken);

        var saved = await planRepository.GetAsync(coachPlan.Id, membership.UserId, cancellationToken);
        return saved is null
            ? Result<CoachPlanDto>.Failure(CoachErrors.PlanNotFound)
            : Result<CoachPlanDto>.Success(CoachPlanMapping.ToDto(saved));
    }
}
