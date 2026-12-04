using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Application.Features.Roles.Commands.AssignRolePermissions;
using Core.Application.Features.Roles.Commands.CreateRole;
using Core.Application.Features.Roles.Commands.UpdateRole;
using Core.Application.Features.Roles.Queries.GetRoles;
using Core.Domain.Identity;

namespace Core.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class RolesController : ControllerBase
{
    private readonly IMediator _mediator;

    public RolesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Returns roles visible to the current caller based on workspace scope and role-level rules.
    /// </summary>
    /// <param name="page">1-based page number.</param>
    /// <param name="pageSize">Rows per page (default 50, at most 100).</param>
    /// <param name="search">Optional case-insensitive match on the role name.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>One page of the roles visible to the current caller.</returns>
    [HttpGet]
    [Authorize(Policy = PermissionCatalog.Policies.RolesManage)]
    public async Task<IActionResult> Get(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GetRolesQuery(page, pageSize, search), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>
    /// Creates a new role within the caller's allowed scope and permission delegation constraints.
    /// </summary>
    /// <param name="command">The role creation request.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The created role id.</returns>
    [HttpPost]
    [Authorize(Policy = PermissionCatalog.Policies.RolesManage)]
    public async Task<IActionResult> Create(CreateRoleCommand command, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>
    /// Updates role metadata and level, enforcing role-level hierarchy and workspace scope rules.
    /// </summary>
    /// <param name="roleId">The role id to update.</param>
    /// <param name="command">The role update request.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>An operation result.</returns>
    [HttpPut("{roleId:guid}")]
    [Authorize(Policy = PermissionCatalog.Policies.RolesManage)]
    public async Task<IActionResult> Update(Guid roleId, UpdateRoleCommand command, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command with { RoleId = roleId }, cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>
    /// Replaces the role permissions list, enforcing permission delegation and role-level rules.
    /// </summary>
    /// <param name="roleId">The role id whose permissions should be updated.</param>
    /// <param name="command">The permission assignment request.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>An operation result.</returns>
    [HttpPut("{roleId:guid}/permissions")]
    [Authorize(Policy = PermissionCatalog.Policies.RolesManage)]
    public async Task<IActionResult> AssignPermissions(Guid roleId, AssignRolePermissionsCommand command, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command with { RoleId = roleId }, cancellationToken);
        return this.ToActionResult(result);
    }
}
