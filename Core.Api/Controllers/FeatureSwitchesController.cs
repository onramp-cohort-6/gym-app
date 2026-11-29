using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Application.Features.FeatureSwitches.Commands.SetMembershipFeature;
using Core.Application.Features.FeatureSwitches.Commands.SetPlatformFeature;
using Core.Application.Features.FeatureSwitches.Commands.SetWorkspaceFeature;
using Core.Application.Features.FeatureSwitches.Queries.GetMembershipFeatures;
using Core.Application.Features.FeatureSwitches.Queries.GetPlatformFeatures;
using Core.Application.Features.FeatureSwitches.Queries.GetWorkspaceFeatures;

namespace Core.Api.Controllers;

/// <summary>
/// Feature switches at the three levels (platform, organisation, membership). Each handler checks who is
/// calling: platform admin for the first two, organisation admin (or platform admin) for the third.
/// </summary>
[ApiController]
[Authorize]
public sealed class FeatureSwitchesController(IMediator mediator) : ControllerBase
{
    public sealed record SetFeatureBody(bool Enabled);

    [HttpGet("api/v1/platform/features")]
    public async Task<IActionResult> GetPlatform(CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new GetPlatformFeaturesQuery(), cancellationToken));

    [HttpPut("api/v1/platform/features/{key}")]
    public async Task<IActionResult> SetPlatform(string key, SetFeatureBody body, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new SetPlatformFeatureCommand(key, body.Enabled), cancellationToken));

    [HttpGet("api/v1/platform/workspaces/{workspaceId:guid}/features")]
    public async Task<IActionResult> GetWorkspace(Guid workspaceId, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new GetWorkspaceFeaturesQuery(workspaceId), cancellationToken));

    [HttpPut("api/v1/platform/workspaces/{workspaceId:guid}/features/{key}")]
    public async Task<IActionResult> SetWorkspace(Guid workspaceId, string key, SetFeatureBody body, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new SetWorkspaceFeatureCommand(workspaceId, key, body.Enabled), cancellationToken));

    [HttpGet("api/v1/workspaces/{workspaceId:guid}/members/{userId:guid}/features")]
    public async Task<IActionResult> GetMembership(Guid workspaceId, Guid userId, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new GetMembershipFeaturesQuery(workspaceId, userId), cancellationToken));

    [HttpPut("api/v1/workspaces/{workspaceId:guid}/members/{userId:guid}/features/{key}")]
    public async Task<IActionResult> SetMembership(Guid workspaceId, Guid userId, string key, SetFeatureBody body, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new SetMembershipFeatureCommand(workspaceId, userId, key, body.Enabled), cancellationToken));
}
