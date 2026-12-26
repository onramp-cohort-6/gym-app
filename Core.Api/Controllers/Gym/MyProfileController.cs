using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Gyms.MyProfile.GetMyInviteCode;
using Core.Application.Features.Gyms.MyProfile.GetMyMemberProfile;
using Core.Application.Features.Gyms.MyProfile.UpdateMyMemberProfile;
using Core.Application.Features.Gyms.MyProfile.UpdateMyPreferences;

namespace Core.Api.Controllers.Gym;

/// <summary>M1 the caller's own profile, preferences and invite code (contract "M1 Sign in, gyms and profile").</summary>
[ApiController]
[Route("api/v1/me")]
[Authorize]
[GymModule(GymModuleTag.M1)]
public sealed class MyProfileController(IMediator mediator) : ControllerBase
{
    /// <summary>The caller's profile in the session gym. Any member.</summary>
    [HttpGet("profile")]
    [ProducesResponseType<BaseResponse<MyProfileDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProfile(CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new GetMyMemberProfileQuery(), cancellationToken));

    /// <summary>Update name, bio, goals, experience, preferred times, date of birth (ddMMyyyy) and gender. Any member.</summary>
    [HttpPut("profile")]
    [ProducesResponseType<BaseResponse<MyProfileDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateMyProfileRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdateMyMemberProfileCommand(
            request.FirstName, request.LastName, request.Bio, request.Goals, request.ExperienceLevel,
            request.PreferredTimes, request.DateOfBirth, request.Gender);
        return this.ToActionResult(await mediator.Send(command, cancellationToken));
    }

    /// <summary>Change partner search, leaderboard, push and in-app switches; an omitted field stays unchanged. Any member.</summary>
    [HttpPut("preferences")]
    [ProducesResponseType<BaseResponse<PreferencesDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdatePreferences([FromBody] UpdatePreferencesRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdateMyPreferencesCommand(
            request.LookingForPartner, request.ShowOnLeaderboard, request.PushEnabled, request.InAppEnabled);
        return this.ToActionResult(await mediator.Send(command, cancellationToken));
    }

    /// <summary>The caller's member invite code, made on first use. Any member.</summary>
    [HttpGet("invite-code")]
    [ProducesResponseType<BaseResponse<InviteCodeDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetInviteCode(CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new GetMyInviteCodeCommand(), cancellationToken));
}
