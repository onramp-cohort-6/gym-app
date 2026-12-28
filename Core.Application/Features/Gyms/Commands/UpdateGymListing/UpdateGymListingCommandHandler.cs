using MediatR;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Gyms;

namespace Core.Application.Features.Gyms.Commands.UpdateGymListing;

public sealed class UpdateGymListingCommandHandler(
    ICallerContextService callerContextService,
    IGymRepository gymRepository,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IActivityLogService activityLogService) : IRequestHandler<UpdateGymListingCommand, Result<GymListingDto>>
{
    public async Task<Result<GymListingDto>> Handle(UpdateGymListingCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<GymListingDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var workspace = await workspaceRepository.GetByIdAsync(caller.WorkspaceId, cancellationToken);
        if (workspace is null)
            return Result<GymListingDto>.Failure(Error.NotFound("Workspace.NotFound", "Gym not found."));

        var guard = await GymAdminGuard.CheckAsync(caller, workspace, workspaceMembershipRepository, cancellationToken);
        if (!guard.IsSuccess)
            return Result<GymListingDto>.Failure(guard.Error);

        var body = request.Listing;
        var isListed = body.IsListed!.Value; // the validator refused null
        var city = Clean(body.City);
        var address = Clean(body.Address);

        if (city is not null && !DirectoryCatalog.Cities.Any(c => c.Code == city))
            return Result<GymListingDto>.Failure(Error.Validation("Listing.CityNotAllowed", "Choose a city from the list."));

        var openingHours = body.OpeningHours!; // the validator refused null
        var amenityCodes = body.Amenities!; // the validator refused null
        if (GymListingRules.CheckAmenities(amenityCodes) is { } unknownAmenity)
            return Result<GymListingDto>.Failure(unknownAmenity);
        if (GymListingRules.CheckHours(openingHours) is { } invalidHours)
            return Result<GymListingDto>.Failure(invalidHours);

        if (isListed)
        {
            var missing = new Dictionary<string, string[]>();
            if (city is null) missing["city"] = ["Required to list the gym."];
            if (address is null) missing["address"] = ["Required to list the gym."];
            if (body.Latitude is null) missing["latitude"] = ["Required to list the gym."];
            if (body.Longitude is null) missing["longitude"] = ["Required to list the gym."];
            if (missing.Count > 0)
                return Result<GymListingDto>.Failure(Error.Validation("Listing.Incomplete",
                    "Add the city, street address and map location before listing the gym.", missing));
        }

        var settings = await gymRepository.GetSettingsAsync(caller.WorkspaceId, cancellationToken);
        if (settings is null)
        {
            var code = await JoinCodes.GenerateUniqueAsync(gymRepository, cancellationToken);
            if (code is null)
                return Result<GymListingDto>.Failure(Error.Failure("Gym.JoinCodeUnavailable", "Could not generate a join code. Try again."));
            settings = new GymSettings { WorkspaceId = caller.WorkspaceId, JoinCode = code, CheckInQrToken = JoinCodes.GenerateQrToken() };
            gymRepository.Add(settings);
        }

        settings.IsListed = isListed;
        settings.City = city;
        settings.Area = Clean(body.Area);
        settings.ShowPhone = body.ShowPhone!.Value; // the validator refused null
        settings.Description = Clean(body.Description);
        settings.Address = address;
        settings.Latitude = body.Latitude;
        settings.Longitude = body.Longitude;

        var hours = openingHours.Select(x => new GymOpeningHours
        {
            Id = Guid.NewGuid(),
            WorkspaceId = caller.WorkspaceId,
            DayOfWeek = x.DayOfWeek,
            OpensAt = x.OpensAt,
            ClosesAt = x.ClosesAt,
        }).ToList();
        var amenities = amenityCodes.Distinct().Select(x => new GymAmenity { WorkspaceId = caller.WorkspaceId, Code = x }).ToList();

        await gymRepository.SaveListingAsync(settings, hours, amenities, cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: caller.WorkspaceId,
            entityType: "Gym",
            entityId: caller.WorkspaceId,
            action: "ListingChanged",
            metadata: System.Text.Json.JsonSerializer.Serialize(new { isListed, showPhone = settings.ShowPhone }),
            cancellationToken: cancellationToken);

        return Result<GymListingDto>.Success(GymListingMapping.ToDto(workspace, settings, hours, amenities.Select(a => a.Code).ToList()));
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
