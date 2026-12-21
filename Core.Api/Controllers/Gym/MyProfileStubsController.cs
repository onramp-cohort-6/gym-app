using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.Gyms.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M1 the caller's own profile, preferences and invite code (contract "M1 Sign in, gyms and profile"). Stubs.</summary>
[ApiController]
[Route("api/v1/me")]
[Authorize]
[GymModule(GymModuleTag.M1)]
public sealed class MyProfileStubsController : ControllerBase
{
    /// <summary>The caller's profile in the session gym. Any member.</summary>
    [HttpGet("profile")]
    [Stub]
    [ProducesResponseType<BaseResponse<MyProfileDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<MyProfileDto>> GetProfile() => this.StubOk(ProfileSamples.Layla);

    /// <summary>Update name, bio, goals, experience, preferred times, date of birth (ddMMyyyy) and gender. Any member.</summary>
    [HttpPut("profile")]
    [Stub]
    [ProducesResponseType<BaseResponse<MyProfileDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<MyProfileDto>> UpdateProfile([FromBody] UpdateMyProfileRequest request) =>
        this.StubOk(ProfileSamples.Layla with
        {
            FirstName = request.FirstName,
            LastName = request.LastName,
            DisplayName = $"{request.FirstName} {request.LastName}",
            Bio = request.Bio,
            Goals = request.Goals,
            ExperienceLevel = request.ExperienceLevel,
            PreferredTimes = request.PreferredTimes ?? [],
            DateOfBirth = request.DateOfBirth,
            Gender = request.Gender,
        });

    /// <summary>Change partner search, leaderboard, push and in-app switches; an omitted field stays unchanged. Any member.</summary>
    [HttpPut("preferences")]
    [Stub]
    [ProducesResponseType<BaseResponse<PreferencesDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PreferencesDto>> UpdatePreferences([FromBody] UpdatePreferencesRequest request)
    {
        var p = ProfileSamples.Layla;
        return this.StubOk(new PreferencesDto(request.LookingForPartner ?? p.LookingForPartner, request.ShowOnLeaderboard ?? p.ShowOnLeaderboard,
            request.PushEnabled ?? p.PushEnabled, request.InAppEnabled ?? p.InAppEnabled));
    }

    /// <summary>The caller's member invite code, made on first use. Any member.</summary>
    [HttpGet("invite-code")]
    [Stub]
    [ProducesResponseType<BaseResponse<InviteCodeDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<InviteCodeDto>> GetInviteCode() => this.StubOk(new InviteCodeDto(ProfileSamples.InviteCode));
}
