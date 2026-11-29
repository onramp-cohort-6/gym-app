using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Application.Features.Profile.Commands.DeleteAvatar;
using Core.Application.Features.Profile.Commands.UploadAvatar;
using Core.Domain.Identity;

namespace Core.Api.Controllers;

[ApiController]
[Route("api/v1/users")]
[Authorize]
public sealed class UserAvatarsController(IMediator mediator) : ControllerBase
{
    [HttpPost("me/avatar")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadOwnAvatar(IFormFile file, CancellationToken cancellationToken)
    {
        var callerId = GetCallerId();
        if (callerId is null) return Unauthorized();

        await using var stream = file.OpenReadStream();
        var result = await mediator.Send(new UploadAvatarCommand(callerId.Value, stream, file.ContentType, file.Length), cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpDelete("me/avatar")]
    public async Task<IActionResult> DeleteOwnAvatar(CancellationToken cancellationToken)
    {
        var callerId = GetCallerId();
        if (callerId is null) return Unauthorized();

        var result = await mediator.Send(new DeleteAvatarCommand(callerId.Value), cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("{userId:guid}/avatar")]
    [Authorize(Policy = PermissionCatalog.Policies.UsersManage)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadUserAvatar(Guid userId, IFormFile file, CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();
        var result = await mediator.Send(new UploadAvatarCommand(userId, stream, file.ContentType, file.Length), cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpDelete("{userId:guid}/avatar")]
    [Authorize(Policy = PermissionCatalog.Policies.UsersManage)]
    public async Task<IActionResult> DeleteUserAvatar(Guid userId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new DeleteAvatarCommand(userId), cancellationToken);
        return this.ToActionResult(result);
    }

    private Guid? GetCallerId()
    {
        var value = User.Claims
            .FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Sub || c.Type == ClaimTypes.NameIdentifier)
            ?.Value;
        return Guid.TryParse(value, out var id) ? id : null;
    }
}
