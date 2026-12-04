using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Application.Features.Users.Commands.BulkDeleteUsers;
using Core.Application.Features.Users.Commands.CreateUser;
using Core.Application.Features.Users.Commands.DeleteUser;
using Core.Application.Features.Users.Commands.ResetPassword;
using Core.Application.Features.Users.Commands.RestoreUser;
using Core.Application.Features.Users.Commands.UpdateUser;
using Core.Application.Features.Auth.Queries.GetUserWorkspaces;
using Core.Application.Features.Users.Queries.GetUserById;
using Core.Application.Features.Users.Queries.GetUsers;
using Core.Domain.Identity;

namespace Core.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class UsersController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = PermissionCatalog.Policies.UsersRead)]
    public async Task<IActionResult> Get(
        [FromQuery] Guid? workspaceId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetUsersQuery(workspaceId, page, pageSize), cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpGet("{userId:guid}")]
    [Authorize(Policy = PermissionCatalog.Policies.UsersRead)]
    public async Task<IActionResult> GetById(Guid userId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetUserByIdQuery(userId), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>SuperAdmin-only — "click on any user, see his workspaces and role in each",
    /// authorization checked in the handler.</summary>
    [HttpGet("{userId:guid}/workspaces")]
    public async Task<IActionResult> GetWorkspaces(Guid userId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetUserWorkspacesQuery(userId), cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost]
    [Authorize(Policy = PermissionCatalog.Policies.UsersCreate)]
    public async Task<IActionResult> Create(CreateUserCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPut("{userId:guid}")]
    [Authorize(Policy = PermissionCatalog.Policies.UsersManage)]
    public async Task<IActionResult> Update(Guid userId, UpdateUserCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command with { UserId = userId }, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpDelete("{userId:guid}")]
    [Authorize(Policy = PermissionCatalog.Policies.UsersDelete)]
    public async Task<IActionResult> Delete(Guid userId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new DeleteUserCommand(userId), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Deletes up to 100 users in one request with the single delete's permission and rules, and answers one result
    /// per id (a refusal for one id never blocks the others).</summary>
    [HttpPost("bulk-delete")]
    [Authorize(Policy = PermissionCatalog.Policies.UsersDelete)]
    public async Task<IActionResult> BulkDelete(BulkDeleteUsersCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("{userId:guid}/restore")]
    [Authorize(Policy = PermissionCatalog.Policies.UsersDelete)]
    public async Task<IActionResult> Restore(Guid userId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new RestoreUserCommand(userId), cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("{userId:guid}/reset-password")]
    [Authorize(Policy = PermissionCatalog.Policies.UsersManage)]
    public async Task<IActionResult> ResetPassword(Guid userId, ResetPasswordCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command with { UserId = userId }, cancellationToken);
        return this.ToActionResult(result);
    }
}
