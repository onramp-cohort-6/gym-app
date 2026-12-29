using FluentValidation;
using MediatR;
using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Points.Contracts;
using Core.Domain.Points;

namespace Core.Application.Features.Points.Admin;

/// <summary>Every double-points window of the gym, newest start first (<c>GET /double-points-windows</c>, <c>points.rules.manage</c>).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymCheckIn)]
public sealed record GetDoublePointsWindowsQuery : IQuery<ListResponse<DoublePointsWindowDto>>;

public sealed class GetDoublePointsWindowsQueryHandler(
    ICallerContextService callerContextService,
    IPointAdminRepository windows) : IRequestHandler<GetDoublePointsWindowsQuery, Result<ListResponse<DoublePointsWindowDto>>>
{
    public async Task<Result<ListResponse<DoublePointsWindowDto>>> Handle(GetDoublePointsWindowsQuery request, CancellationToken cancellationToken)
    {
        var caller = await callerContextService.GetAsync(cancellationToken);
        if (!caller.IsSuccess)
            return Result<ListResponse<DoublePointsWindowDto>>.Failure(caller.Error);

        var rows = (await windows.ListWindowsAsync(cancellationToken)).Select(WindowRules.ToDto).ToList();
        return Result<ListResponse<DoublePointsWindowDto>>.Success(new ListResponse<DoublePointsWindowDto>(rows));
    }
}

internal static class WindowRules
{
    public const int MaxMultiplier = 10;

    public static DoublePointsWindowDto ToDto(DoublePointsWindow w) => new(w.Id, w.Name, w.StartsAt, w.EndsAt, w.Multiplier);

    public static Error Overlaps() => Error.Conflict("DoublePoints.Overlaps", "Another double-points window already covers part of this period.");

    public static Error NotFound() => Error.NotFound("DoublePoints.NotFound", "This double-points window does not exist.");

    /// <summary>Shared checks of create and update: a name, an end after the start, a multiplier of 2 to 10.</summary>
    public static void AddRules<T>(AbstractValidator<T> validator, Func<T, string> name, Func<T, DateTimeOffset> starts, Func<T, DateTimeOffset> ends, Func<T, int> multiplier)
    {
        validator.RuleFor(x => name(x)).NotEmpty().MaximumLength(DoublePointsWindow.NameMaxLength);
        validator.RuleFor(x => ends(x)).GreaterThan(x => starts(x)).WithMessage("The window must end after it starts.");
        validator.RuleFor(x => multiplier(x)).InclusiveBetween(2, MaxMultiplier).WithMessage($"The multiplier must be between 2 and {MaxMultiplier}.");
    }
}

/// <summary>Creates a window (<c>POST /double-points-windows</c>). Windows of one gym may not overlap: 409 <c>DoublePoints.Overlaps</c>.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymCheckIn)]
public sealed record CreateDoublePointsWindowCommand(string Name, DateTimeOffset StartsAt, DateTimeOffset EndsAt, int Multiplier) : ICommand<DoublePointsWindowDto>;

public sealed class CreateDoublePointsWindowCommandValidator : AbstractValidator<CreateDoublePointsWindowCommand>
{
    public CreateDoublePointsWindowCommandValidator() => WindowRules.AddRules(this, x => x.Name, x => x.StartsAt, x => x.EndsAt, x => x.Multiplier);
}

public sealed class CreateDoublePointsWindowCommandHandler(
    ICallerContextService callerContextService,
    IPointAdminRepository windows,
    IActivityLogService activityLogService) : IRequestHandler<CreateDoublePointsWindowCommand, Result<DoublePointsWindowDto>>
{
    public async Task<Result<DoublePointsWindowDto>> Handle(CreateDoublePointsWindowCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<DoublePointsWindowDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var result = await windows.RunWindowExclusiveAsync(caller.WorkspaceId, async () =>
        {
            if (await windows.WindowOverlapsAsync(request.StartsAt, request.EndsAt, null, cancellationToken))
                return Result<DoublePointsWindowDto>.Failure(WindowRules.Overlaps());

            var window = new DoublePointsWindow
            {
                Id = Guid.NewGuid(), WorkspaceId = caller.WorkspaceId, Name = request.Name.Trim(),
                StartsAt = request.StartsAt, EndsAt = request.EndsAt, Multiplier = request.Multiplier,
            };
            windows.AddWindow(window);
            await windows.SaveChangesAsync(cancellationToken);
            return Result<DoublePointsWindowDto>.Success(WindowRules.ToDto(window));
        }, cancellationToken);

        if (result.IsSuccess)
            await activityLogService.LogAsync(caller.UserId, caller.WorkspaceId, "DoublePointsWindow", result.Value!.Id, "Created", null, cancellationToken);
        return result;
    }
}

/// <summary>Changes a window (<c>PUT /double-points-windows/{id}</c>): 404 <c>DoublePoints.NotFound</c>, 409 <c>DoublePoints.Overlaps</c>.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymCheckIn)]
public sealed record UpdateDoublePointsWindowCommand(Guid Id, string Name, DateTimeOffset StartsAt, DateTimeOffset EndsAt, int Multiplier) : ICommand<DoublePointsWindowDto>;

public sealed class UpdateDoublePointsWindowCommandValidator : AbstractValidator<UpdateDoublePointsWindowCommand>
{
    public UpdateDoublePointsWindowCommandValidator() => WindowRules.AddRules(this, x => x.Name, x => x.StartsAt, x => x.EndsAt, x => x.Multiplier);
}

public sealed class UpdateDoublePointsWindowCommandHandler(
    ICallerContextService callerContextService,
    IPointAdminRepository windows,
    IActivityLogService activityLogService) : IRequestHandler<UpdateDoublePointsWindowCommand, Result<DoublePointsWindowDto>>
{
    public async Task<Result<DoublePointsWindowDto>> Handle(UpdateDoublePointsWindowCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<DoublePointsWindowDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var result = await windows.RunWindowExclusiveAsync(caller.WorkspaceId, async () =>
        {
            var window = await windows.GetWindowAsync(request.Id, cancellationToken);
            if (window is null)
                return Result<DoublePointsWindowDto>.Failure(WindowRules.NotFound());
            if (await windows.WindowOverlapsAsync(request.StartsAt, request.EndsAt, window.Id, cancellationToken))
                return Result<DoublePointsWindowDto>.Failure(WindowRules.Overlaps());

            window.Name = request.Name.Trim();
            window.StartsAt = request.StartsAt;
            window.EndsAt = request.EndsAt;
            window.Multiplier = request.Multiplier;
            await windows.SaveChangesAsync(cancellationToken);
            return Result<DoublePointsWindowDto>.Success(WindowRules.ToDto(window));
        }, cancellationToken);

        if (result.IsSuccess)
            await activityLogService.LogAsync(caller.UserId, caller.WorkspaceId, "DoublePointsWindow", request.Id, "Changed", null, cancellationToken);
        return result;
    }
}

/// <summary>Deletes a window (<c>DELETE /double-points-windows/{id}</c>). Points already paid with it keep their multiplier in the ledger.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymCheckIn)]
public sealed record DeleteDoublePointsWindowCommand(Guid Id) : ICommand;

public sealed class DeleteDoublePointsWindowCommandHandler(
    ICallerContextService callerContextService,
    IPointAdminRepository windows,
    IActivityLogService activityLogService) : IRequestHandler<DeleteDoublePointsWindowCommand, Result>
{
    public async Task<Result> Handle(DeleteDoublePointsWindowCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var window = await windows.GetWindowAsync(request.Id, cancellationToken);
        if (window is null)
            return Result.Failure(WindowRules.NotFound());

        windows.RemoveWindow(window);
        await windows.SaveChangesAsync(cancellationToken);
        await activityLogService.LogAsync(caller.UserId, caller.WorkspaceId, "DoublePointsWindow", request.Id, "Deleted", null, cancellationToken);
        return Result.Success();
    }
}
