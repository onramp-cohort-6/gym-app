using Core.Application.Features.AccountLogs.Queries.GetMyLogs;
using Core.Application.Features.Tickets.Commands.AddTicketComment;
using Core.Application.Features.Tickets.Commands.AssignTicket;
using Core.Application.Features.Tickets.Commands.CreateTicket;
using Core.Application.Features.Tickets.Commands.UpdateTicketStatus;
using Core.Application.Features.Tickets.Queries.GetMyTickets;
using Core.Application.Features.Tickets.Queries.GetTicketById;
using Core.Domain.Identity;
using Core.Domain.Tickets;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

[Collection("Integration")]
public sealed class TicketManagementTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    // ── CreateTicket ───────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateTicket_succeeds_and_persists_to_database()
    {
        var (actor, workspace) = await SeedActorAsync();

        await using var ctx = As(actor.Id, actor.Email);
        var result = await ctx.Sender.Send(new CreateTicketCommand("My first ticket"));

        Assert.True(result.IsSuccess, result.Error.Message);

        await using var db = SeedDb();
        var saved = await db.Tickets.FindAsync(result.Value);
        Assert.NotNull(saved);
        Assert.Equal(workspace.Id, saved.WorkspaceId);
        Assert.Equal(actor.Id, saved.CreatedByUserId);
        Assert.Equal(TicketStatus.Open, saved.Status);
    }

    [Fact]
    public async Task CreateTicket_writes_a_fetchable_activity_timeline_event()
    {
        var (actor, _) = await SeedActorAsync();

        await using var createCtx = As(actor.Id, actor.Email);
        var created = await createCtx.Sender.Send(new CreateTicketCommand("Timeline ticket"));
        Assert.True(created.IsSuccess);

        await using var logCtx = As(actor.Id, actor.Email);
        var logs = await logCtx.Sender.Send(new GetMyLogsQuery());

        Assert.True(logs.IsSuccess, logs.Error.Message);
        var allEvents = logs.Value!.Data.SelectMany(g => g.Events).ToList();
        Assert.Contains(allEvents, e => e.Type == "CREATE-TICKET");
    }

    // ── AddTicketComment ───────────────────────────────────────────────────────

    [Fact]
    public async Task AddTicketComment_owner_can_comment_and_it_persists()
    {
        var (actor, _) = await SeedActorAsync();
        var ticketId = await CreateTicketAsync(actor);

        await using var ctx = As(actor.Id, actor.Email);
        var result = await ctx.Sender.Send(new AddTicketCommentCommand(ticketId, "Looking into it"));

        Assert.True(result.IsSuccess, result.Error.Message);

        await using var db = SeedDb();
        Assert.Contains(db.TicketComments, c => c.TicketId == ticketId && c.Body == "Looking into it");
    }

    [Fact]
    public async Task AddTicketComment_non_owner_non_assignee_returns_forbidden()
    {
        var (owner, workspace) = await SeedActorAsync();
        var stranger = await SeedUserAsync(workspace.Id, UserRoleId);
        var ticketId = await CreateTicketAsync(owner);

        await using var ctx = As(stranger.Id, stranger.Email);
        var result = await ctx.Sender.Send(new AddTicketCommentCommand(ticketId, "Not mine"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Ticket.Forbidden", result.Error.Code);
    }

    [Fact]
    public async Task AddTicketComment_non_existent_ticket_returns_not_found()
    {
        var (actor, _) = await SeedActorAsync();

        await using var ctx = As(actor.Id, actor.Email);
        var result = await ctx.Sender.Send(new AddTicketCommentCommand(Guid.NewGuid(), "Hi"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Ticket.NotFound", result.Error.Code);
    }

    // ── UpdateTicketStatus ─────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateTicketStatus_owner_can_update_own_ticket()
    {
        var (actor, _) = await SeedActorAsync();
        var ticketId = await CreateTicketAsync(actor);

        await using var ctx = As(actor.Id, actor.Email);
        var result = await ctx.Sender.Send(new UpdateTicketStatusCommand(ticketId, TicketStatus.Resolved));

        Assert.True(result.IsSuccess, result.Error.Message);

        await using var db = SeedDb();
        Assert.Equal(TicketStatus.Resolved, (await db.Tickets.FindAsync(ticketId))!.Status);
    }

    [Fact]
    public async Task UpdateTicketStatus_non_owner_non_assignee_returns_forbidden()
    {
        var (owner, workspace) = await SeedActorAsync();
        var stranger = await SeedUserAsync(workspace.Id, UserRoleId);
        var ticketId = await CreateTicketAsync(owner);

        await using var ctx = As(stranger.Id, stranger.Email);
        var result = await ctx.Sender.Send(new UpdateTicketStatusCommand(ticketId, TicketStatus.Closed));

        Assert.False(result.IsSuccess);
        Assert.Equal("Ticket.Forbidden", result.Error.Code);
    }

    // ── AssignTicket ───────────────────────────────────────────────────────────

    [Fact]
    public async Task AssignTicket_requires_tickets_manage_permission()
    {
        var (owner, workspace) = await SeedActorAsync();
        var assignee = await SeedUserAsync(workspace.Id, UserRoleId);
        var ticketId = await CreateTicketAsync(owner);

        // owner only holds the User role (no tickets.manage) — cannot assign
        await using var ctx = As(owner.Id, owner.Email);
        var result = await ctx.Sender.Send(new AssignTicketCommand(ticketId, assignee.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Ticket.Forbidden", result.Error.Code);
    }

    [Fact]
    public async Task AssignTicket_admin_can_assign_within_own_workspace()
    {
        var (owner, workspace) = await SeedActorAsync();
        var admin = await SeedUserAsync(workspace.Id, AdminRoleId);
        var assignee = await SeedUserAsync(workspace.Id, UserRoleId);
        var ticketId = await CreateTicketAsync(owner);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new AssignTicketCommand(ticketId, assignee.Id));

        Assert.True(result.IsSuccess, result.Error.Message);

        await using var db = SeedDb();
        Assert.Equal(assignee.Id, (await db.Tickets.FindAsync(ticketId))!.AssigneeUserId);
    }

    /// <summary>
    /// Post-A3, the assignee must hold an active membership in the ticket's workspace.
    /// A caller with tickets.manage in workspace A cannot assign a ticket to a user who
    /// has no membership in A — the handler returns <c>Tickets.AssigneeNotMember</c>.
    /// </summary>
    [Fact]
    public async Task AssignTicket_to_non_member_returns_assignee_not_member()
    {
        var (owner, workspace) = await SeedActorAsync();
        var admin = await SeedUserAsync(workspace.Id, AdminRoleId);
        var ticketId = await CreateTicketAsync(owner);

        // Outsider has no membership in the ticket's workspace
        var outsiderId = Guid.NewGuid();
        var outsider = new User
        {
            Id = outsiderId,
            Email = $"out-{Uid()}@test.local",
            PasswordHash = "x",
            IsActive = true,
            Mfa = new MfaSettings { UserId = outsiderId },
            Notifications = new NotificationSettings { UserId = outsiderId },
        };

        await using (var db = SeedDb())
        {
            db.Users.Add(outsider);
            await db.SaveChangesAsync();
        }

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new AssignTicketCommand(ticketId, outsider.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Tickets.AssigneeNotMember", result.Error.Code);
    }

    [Fact]
    public async Task AssignTicket_cross_workspace_admin_returns_forbidden()
    {
        var (owner, _) = await SeedActorAsync();
        var otherWorkspace = new Workspace { Id = Guid.NewGuid(), Name = $"Other-{Uid()}" };
        var foreignAdminId = Guid.NewGuid();
        var foreignAdmin = new User
        {
            Id = foreignAdminId,
            Email = $"fadm-{Uid()}@test.local",
            PasswordHash = "x",
            LastWorkspaceId = otherWorkspace.Id,
            IsActive = true,
            Mfa = new MfaSettings { UserId = foreignAdminId },
            Notifications = new NotificationSettings { UserId = foreignAdminId },
        };
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(otherWorkspace);
            db.Users.Add(foreignAdmin);
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = foreignAdminId, WorkspaceId = otherWorkspace.Id,
                RoleId = AdminRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
        }
        var ticketId = await CreateTicketAsync(owner);

        await using var ctx = As(foreignAdmin.Id, foreignAdmin.Email);
        var result = await ctx.Sender.Send(new AssignTicketCommand(ticketId, foreignAdmin.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Ticket.OutOfScope", result.Error.Code);
    }

    // ── GetMyTickets / GetTicketById ───────────────────────────────────────────

    [Fact]
    public async Task GetMyTickets_returns_owned_and_assigned_tickets()
    {
        var (actor, workspace) = await SeedActorAsync();
        var admin = await SeedUserAsync(workspace.Id, AdminRoleId);
        var owned = await CreateTicketAsync(actor);

        var assignedTicketOwner = await SeedUserAsync(workspace.Id, UserRoleId);
        var assignedId = await CreateTicketAsync(assignedTicketOwner);
        await using (var adminCtx = As(admin.Id, admin.Email))
        {
            var assignResult = await adminCtx.Sender.Send(new AssignTicketCommand(assignedId, actor.Id));
            Assert.True(assignResult.IsSuccess);
        }

        await using var ctx = As(actor.Id, actor.Email);
        var result = await ctx.Sender.Send(new GetMyTicketsQuery());

        Assert.True(result.IsSuccess, result.Error.Message);
        Assert.Contains(result.Value!.Items, t => t.Id == owned);
        Assert.Contains(result.Value!.Items, t => t.Id == assignedId);
    }

    [Fact]
    public async Task GetTicketById_includes_comments()
    {
        var (actor, _) = await SeedActorAsync();
        var ticketId = await CreateTicketAsync(actor);

        await using (var commentCtx = As(actor.Id, actor.Email))
        {
            var commentResult = await commentCtx.Sender.Send(new AddTicketCommentCommand(ticketId, "First comment"));
            Assert.True(commentResult.IsSuccess);
        }

        await using var ctx = As(actor.Id, actor.Email);
        var result = await ctx.Sender.Send(new GetTicketByIdQuery(ticketId));

        Assert.True(result.IsSuccess, result.Error.Message);
        Assert.Single(result.Value!.Comments);
        Assert.Equal("First comment", result.Value.Comments[0].Body);
    }

    // ── Private helpers ────────────────────────────────────────────────────────

    private async Task<(User Actor, Workspace Workspace)> SeedActorAsync()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"T-{Uid()}" };
        var actorId = Guid.NewGuid();
        var actor = new User
        {
            Id = actorId,
            Email = $"actor-{Uid()}@test.local",
            PasswordHash = "x",
            LastWorkspaceId = workspace.Id,
            IsActive = true,
            Mfa = new MfaSettings { UserId = actorId },
            Notifications = new NotificationSettings { UserId = actorId },
        };
        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(actor);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = actorId, WorkspaceId = workspace.Id,
            RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return (actor, workspace);
    }

    private async Task<User> SeedUserAsync(Guid workspaceId, Guid roleId)
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"user-{Uid()}@test.local",
            PasswordHash = "x",
            LastWorkspaceId = workspaceId,
            IsActive = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            WorkspaceId = workspaceId,
            RoleId = roleId,
            IsActive = true,
            JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return user;
    }

    private async Task<Guid> CreateTicketAsync(User owner)
    {
        await using var ctx = As(owner.Id, owner.Email);
        var result = await ctx.Sender.Send(new CreateTicketCommand($"Ticket-{Uid()}"));
        Assert.True(result.IsSuccess, result.Error.Message);
        return result.Value;
    }
}
