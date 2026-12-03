using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Core.Api.Authentication;
using Core.Api.Common.Mapping;
using Core.Application.Features.Changelog.Commands.AddChangelogEntry;
using Core.Application.Features.Changelog.Commands.CreateChangelogRelease;
using Core.Application.Features.Changelog.Commands.DeleteChangelogEntry;
using Core.Application.Features.Changelog.Commands.DeleteChangelogRelease;
using Core.Application.Features.Changelog.Commands.UpdateChangelogRelease;
using Core.Application.Features.Changelog.Queries.GetChangelog;
using Core.Application.Features.Changelog.Queries.GetChangelogReleaseById;
using Core.Domain.Identity;

namespace Core.Api.Controllers;

[ApiController]
[Route("api/v1/changelog")]
[Authorize]
public sealed class ChangelogController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [AcceptsApiKey, EnableRateLimiting(ApiKeyDefaults.RateLimitPolicy)]
    [Authorize(Policy = PermissionCatalog.Policies.ChangelogRead)]
    public async Task<IActionResult> GetChangelog(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
        => this.ToActionResult(await mediator.Send(new GetChangelogQuery(page, pageSize), cancellationToken));

    [HttpGet("{releaseId:guid}")]
    [AcceptsApiKey, EnableRateLimiting(ApiKeyDefaults.RateLimitPolicy)]
    [Authorize(Policy = PermissionCatalog.Policies.ChangelogRead)]
    public async Task<IActionResult> GetById(Guid releaseId, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new GetChangelogReleaseByIdQuery(releaseId), cancellationToken));

    [HttpPost]
    [Authorize(Policy = PermissionCatalog.Policies.ChangelogWrite)]
    public async Task<IActionResult> Create(CreateChangelogReleaseCommand command, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(command, cancellationToken));

    [HttpPut("{releaseId:guid}")]
    [Authorize(Policy = PermissionCatalog.Policies.ChangelogWrite)]
    public async Task<IActionResult> Update(Guid releaseId, UpdateChangelogReleaseCommand command, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(command with { ChangelogReleaseId = releaseId }, cancellationToken));

    [HttpDelete("{releaseId:guid}")]
    [Authorize(Policy = PermissionCatalog.Policies.ChangelogWrite)]
    public async Task<IActionResult> Delete(Guid releaseId, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new DeleteChangelogReleaseCommand(releaseId), cancellationToken));

    [HttpPost("{releaseId:guid}/entries")]
    [Authorize(Policy = PermissionCatalog.Policies.ChangelogWrite)]
    public async Task<IActionResult> AddEntry(Guid releaseId, AddChangelogEntryCommand command, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(command with { ChangelogReleaseId = releaseId }, cancellationToken));

    [HttpDelete("{releaseId:guid}/entries/{entryId:guid}")]
    [Authorize(Policy = PermissionCatalog.Policies.ChangelogWrite)]
    public async Task<IActionResult> DeleteEntry(Guid releaseId, Guid entryId, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new DeleteChangelogEntryCommand(releaseId, entryId), cancellationToken));
}
