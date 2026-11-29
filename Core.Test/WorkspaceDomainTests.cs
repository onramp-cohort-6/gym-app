using Microsoft.EntityFrameworkCore;
using Core.Application.Features.Users.Commands.CreateUser;
using Core.Application.Features.Workspaces.Commands.AddWorkspaceMember;
using Core.Application.Features.Workspaces.Commands.InviteWorkspaceMember;
using Core.Application.Features.Workspaces.Commands.SetWorkspaceDomains;
using Core.Application.Features.Workspaces.Queries.GetWorkspaceDomains;
using Core.Application.Features.Workspaces.Queries.GetWorkspaceFlaggedMembers;
using Core.Domain.Identity;
using Core.Infrastructure.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>S6: allowed email domains of a Managed organisation — exact match, no wildcard, flag-don't-remove.</summary>
[Collection("Integration")]
public sealed class WorkspaceDomainTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string Password = "Str0ng!Passw0rd#1";
    private static readonly PasswordHasher Hasher = new();

    // ── the pure rules ────────────────────────────────────────────────────────

    [Theory]
    [InlineData("Example.COM", "example.com")]
    [InlineData("  corp.example.co.uk ", "corp.example.co.uk")]
    public void Valid_domains_are_normalised(string input, string expected) =>
        Assert.Equal(expected, EmailDomainRules.Normalize(input));

    [Theory]
    [InlineData("*.example.com")]
    [InlineData("user@example.com")]
    [InlineData("example")]
    [InlineData("localhost")]
    [InlineData("example.com/path")]
    [InlineData("")]
    public void Wildcards_emails_paths_and_bare_names_are_not_domains(string input) =>
        Assert.Null(EmailDomainRules.Normalize(input));

    [Fact]
    public void Matching_is_exact_case_insensitive_and_never_by_sub_domain()
    {
        string[] allowed = ["example.com"];
        Assert.True(EmailDomainRules.Allows(allowed, "Anna@EXAMPLE.com"));
        Assert.False(EmailDomainRules.Allows(allowed, "anna@mail.example.com"));
        Assert.False(EmailDomainRules.Allows(allowed, "anna@notexample.com"));
        Assert.False(EmailDomainRules.Allows(allowed, "anna@example.com.evil.io"));
        Assert.True(EmailDomainRules.Allows([], "anyone@anywhere.io"));   // no restriction recorded
    }

    [Fact]
    public void A_name_is_turned_into_an_email_only_with_exactly_one_domain()
    {
        Assert.Equal("anna@example.com", EmailDomainRules.Build("Anna", ["example.com"]));
        Assert.Null(EmailDomainRules.Build("anna", []));
        Assert.Null(EmailDomainRules.Build("anna", ["a.com", "b.com"]));
        Assert.Null(EmailDomainRules.Build("anna@x.com", ["example.com"]));
    }

    // ── setting domains ───────────────────────────────────────────────────────

    [Fact]
    public async Task The_domain_list_is_normalised_deduplicated_logged_and_replaces_the_old_one()
    {
        var (ws, admin) = await SeedManagedWithPlatformAdminAsync();

        await using var ctx = As(admin.Id, admin.Email!);
        var result = await ctx.Sender.Send(new SetWorkspaceDomainsCommand(ws.Id, ["Example.com", "example.com", "Corp.IO"]));
        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Message);
        Assert.Equal(["example.com", "corp.io"], result.Value!.Domains);

        var cleared = await ctx.Sender.Send(new SetWorkspaceDomainsCommand(ws.Id, []));
        Assert.Empty(cleared.Value!.Domains);

        await using var db = SeedDb();
        Assert.Empty((await db.Workspaces.SingleAsync(w => w.Id == ws.Id)).AllowedDomains);
        Assert.Equal(2, await db.ActivityLogs.CountAsync(a => a.Action == "AllowedDomainsChanged" && a.EntityId == ws.Id));
    }

    [Fact]
    public async Task An_invalid_domain_a_personal_organisation_and_a_non_admin_are_refused()
    {
        var (ws, admin) = await SeedManagedWithPlatformAdminAsync();
        var personal = await SeedWorkspaceAsync(WorkspaceKind.Personal);
        var plain = await SeedUserAsync(ws);

        await using (var ctx = As(admin.Id, admin.Email!))
        {
            Assert.Equal("Workspace.InvalidDomain", (await ctx.Sender.Send(new SetWorkspaceDomainsCommand(ws.Id, ["*.example.com"]))).Error.Code);
            Assert.Equal("Workspace.NotManaged", (await ctx.Sender.Send(new SetWorkspaceDomainsCommand(personal.Id, ["example.com"]))).Error.Code);
        }

        await using var asPlain = As(plain.Id, plain.Email!);
        Assert.Equal("Workspace.NotAdmin", (await asPlain.Sender.Send(new SetWorkspaceDomainsCommand(ws.Id, ["example.com"]))).Error.Code);
    }

    [Fact]
    public async Task An_organisation_admin_can_set_the_domains_of_their_own_organisation()
    {
        var ws = await SeedWorkspaceAsync(WorkspaceKind.Managed);
        var orgAdmin = await SeedUserAsync(ws, AdminRoleId);

        await using var ctx = As(orgAdmin.Id, orgAdmin.Email!);
        Assert.True((await ctx.Sender.Send(new SetWorkspaceDomainsCommand(ws.Id, ["example.com"]))).IsSuccess);
    }

    // ── reading the saved domains ─────────────────────────────────────────────

    [Fact]
    public async Task The_saved_domains_can_be_read_by_an_admin_and_a_personal_organisation_reports_not_managed()
    {
        var (ws, platformAdmin) = await SeedManagedWithPlatformAdminAsync(["example.com", "corp.io"]);
        var personal = await SeedWorkspaceAsync(WorkspaceKind.Personal);
        var plain = await SeedUserAsync(ws);

        await using (var ctx = As(platformAdmin.Id, platformAdmin.Email!))
        {
            var managed = await ctx.Sender.Send(new GetWorkspaceDomainsQuery(ws.Id));
            Assert.True(managed.IsSuccess);
            Assert.True(managed.Value!.IsManaged);
            Assert.Equal(["example.com", "corp.io"], managed.Value.Domains);

            var notManaged = await ctx.Sender.Send(new GetWorkspaceDomainsQuery(personal.Id));
            Assert.False(notManaged.Value!.IsManaged);
            Assert.Empty(notManaged.Value.Domains);
        }

        await using var asPlain = As(plain.Id, plain.Email!);
        Assert.Equal("Workspace.NotAdmin", (await asPlain.Sender.Send(new GetWorkspaceDomainsQuery(ws.Id))).Error.Code);
    }

    // ── enforcement on new members ────────────────────────────────────────────

    [Fact]
    public async Task Adding_a_member_checks_the_domain_exactly()
    {
        var (ws, admin) = await SeedManagedWithPlatformAdminAsync(["example.com"]);
        var inside = await SeedUserAsync(emailOverride: $"in-{Uid()}@EXAMPLE.com");
        var sub = await SeedUserAsync(emailOverride: $"sub-{Uid()}@mail.example.com");
        var outside = await SeedUserAsync(emailOverride: $"out-{Uid()}@other.io");

        await using var ctx = As(admin.Id, admin.Email!);
        Assert.True((await ctx.Sender.Send(new AddWorkspaceMemberCommand(ws.Id, inside.Email!, UserRoleId))).IsSuccess);
        Assert.Equal("Workspace.EmailDomainNotAllowed", (await ctx.Sender.Send(new AddWorkspaceMemberCommand(ws.Id, sub.Email!, UserRoleId))).Error.Code);
        Assert.Equal("Workspace.EmailDomainNotAllowed", (await ctx.Sender.Send(new AddWorkspaceMemberCommand(ws.Id, outside.Email!, UserRoleId))).Error.Code);
    }

    [Fact]
    public async Task Inviting_checks_the_domain_and_an_organisation_without_domains_accepts_anyone()
    {
        var (restricted, admin) = await SeedManagedWithPlatformAdminAsync(["example.com"]);
        var open = await SeedWorkspaceAsync(WorkspaceKind.Managed);

        await using var ctx = As(admin.Id, admin.Email!);
        var refused = await ctx.Sender.Send(new InviteWorkspaceMemberCommand(restricted.Id, $"x-{Uid()}@other.io", UserRoleId));
        Assert.Equal("Workspace.EmailDomainNotAllowed", refused.Error.Code);

        var accepted = await ctx.Sender.Send(new InviteWorkspaceMemberCommand(open.Id, $"x-{Uid()}@other.io", UserRoleId));
        Assert.True(accepted.IsSuccess, accepted.IsSuccess ? "" : accepted.Error.Message);
    }

    [Fact]
    public async Task Creating_a_user_checks_the_domain_and_builds_the_email_only_with_one_domain()
    {
        var (one, admin) = await SeedManagedWithPlatformAdminAsync(["example.com"]);
        var two = await SeedWorkspaceAsync(WorkspaceKind.Managed, ["a.com", "b.com"]);
        var name = $"anna{Uid()}";

        await using var ctx = As(admin.Id, admin.Email!);

        // bare name + exactly one domain -> email built
        var built = await ctx.Sender.Send(new CreateUserCommand(null, Password, "A", "B", UserRoleId, one.Id, EmailName: name));
        Assert.True(built.IsSuccess, built.IsSuccess ? "" : built.Error.Message);
        await using (var db = SeedDb())
            Assert.Equal($"{name}@example.com", (await db.Users.SingleAsync(u => u.Id == built.Value)).Email);

        // bare name + several domains -> the full email is required
        Assert.Equal("Users.EmailDomainRequired",
            (await ctx.Sender.Send(new CreateUserCommand(null, Password, "A", "B", UserRoleId, two.Id, EmailName: $"b{Uid()}"))).Error.Code);

        // full email outside the domain -> refused; inside -> fine
        Assert.Equal("Workspace.EmailDomainNotAllowed",
            (await ctx.Sender.Send(new CreateUserCommand($"c{Uid()}@other.io", Password, "A", "B", UserRoleId, one.Id))).Error.Code);
        Assert.True((await ctx.Sender.Send(new CreateUserCommand($"d{Uid()}@EXAMPLE.com", Password, "A", "B", UserRoleId, one.Id))).IsSuccess);
    }

    [Fact]
    public async Task A_username_only_user_is_exempt_from_the_domain_rule()
    {
        var (ws, admin) = await SeedManagedWithPlatformAdminAsync(["example.com"]);

        await using var ctx = As(admin.Id, admin.Email!);
        var created = await ctx.Sender.Send(new CreateUserCommand(null, Password, "N", "O", UserRoleId, ws.Id, Username: $"nomail{Uid()}"));
        Assert.True(created.IsSuccess, created.IsSuccess ? "" : created.Error.Message);
    }

    [Fact]
    public async Task A_personal_organisation_never_applies_domains()
    {
        var personal = await SeedWorkspaceAsync(WorkspaceKind.Personal, ["example.com"]);   // stored directly: Personal ignores it
        var admin = await SeedUserAsync(platformAdmin: true);
        var other = await SeedUserAsync(emailOverride: $"p-{Uid()}@other.io");

        await using var ctx = As(admin.Id, admin.Email!);
        Assert.True((await ctx.Sender.Send(new AddWorkspaceMemberCommand(personal.Id, other.Email!, UserRoleId))).IsSuccess);
    }

    // ── flagging, never removing ──────────────────────────────────────────────

    [Fact]
    public async Task Existing_members_outside_the_new_domains_are_flagged_and_stay_members()
    {
        var ws = await SeedWorkspaceAsync(WorkspaceKind.Managed);
        var admin = await SeedUserAsync(platformAdmin: true);
        var stay = await SeedUserAsync(ws, emailOverride: $"ok-{Uid()}@example.com");
        var outside = await SeedUserAsync(ws, emailOverride: $"old-{Uid()}@legacy.io");
        var noEmail = await SeedUserAsync(ws, noEmail: true);

        await using var ctx = As(admin.Id, admin.Email!);
        var set = await ctx.Sender.Send(new SetWorkspaceDomainsCommand(ws.Id, ["example.com"]));
        Assert.Equal(1, set.Value!.FlaggedMembers);

        var flagged = (await ctx.Sender.Send(new GetWorkspaceFlaggedMembersQuery(ws.Id))).Value!;
        var row = Assert.Single(flagged);
        Assert.Equal(outside.Id, row.UserId);
        Assert.Equal("legacy.io", row.Domain);
        Assert.DoesNotContain(flagged, f => f.UserId == stay.Id || f.UserId == noEmail.Id);

        await using var db = SeedDb();
        Assert.True(await db.WorkspaceMemberships.AnyAsync(m => m.UserId == outside.Id && m.WorkspaceId == ws.Id && m.IsActive));
    }

    [Fact]
    public async Task Only_an_admin_sees_the_flagged_list()
    {
        var ws = await SeedWorkspaceAsync(WorkspaceKind.Managed, ["example.com"]);
        var plain = await SeedUserAsync(ws);

        await using var ctx = As(plain.Id, plain.Email!);
        Assert.Equal("Workspace.NotAdmin", (await ctx.Sender.Send(new GetWorkspaceFlaggedMembersQuery(ws.Id))).Error.Code);
    }

    // ── helpers ───────────────────────────────────────────────────────────────

    private async Task<Workspace> SeedWorkspaceAsync(WorkspaceKind kind, List<string>? domains = null)
    {
        var ws = new Workspace { Id = Guid.NewGuid(), Name = $"s6d-{Uid()}", Kind = kind, AllowedDomains = domains ?? [] };
        await using var db = SeedDb();
        db.Workspaces.Add(ws);
        await db.SaveChangesAsync();
        return ws;
    }

    private async Task<(Workspace Workspace, User Admin)> SeedManagedWithPlatformAdminAsync(List<string>? domains = null)
    {
        var ws = await SeedWorkspaceAsync(WorkspaceKind.Managed, domains);
        var admin = await SeedUserAsync(platformAdmin: true);
        return (ws, admin);
    }

    private async Task<User> SeedUserAsync(
        Workspace? workspace = null, Guid? roleId = null, bool platformAdmin = false,
        string? emailOverride = null, bool noEmail = false)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id,
            Email = noEmail ? null : emailOverride ?? $"s6d-{Uid()}@test.local",
            Username = noEmail ? $"u{Uid()}" : null,
            FirstName = "S6",
            LastName = "Domain",
            PasswordHash = Hasher.HashPassword(Password),
            IsPlatformAdmin = platformAdmin,
            IsActive = true,
            EmailVerified = !noEmail,
            Mfa = new MfaSettings { UserId = id },
            Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        var home = workspace;
        if (home is null)
        {
            home = new Workspace { Id = Guid.NewGuid(), Name = $"home-{Uid()}", Kind = WorkspaceKind.Personal };
            db.Workspaces.Add(home);
        }
        user.LastWorkspaceId = home.Id;
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = home.Id,
            RoleId = roleId ?? (workspace is null ? AdminRoleId : UserRoleId),
            IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return user;
    }
}
