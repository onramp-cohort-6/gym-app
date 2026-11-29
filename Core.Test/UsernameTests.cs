using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Application.Common;
using Core.Application.Features.Account.Commands.ChangeInitialCredentials;
using Core.Application.Features.Auth.Commands.Register;
using Core.Application.Features.Auth.Queries.Login;
using Core.Application.Features.Users.Commands.CreateUser;
using Core.Application.Features.Users.Commands.RestoreUser;
using Core.Application.Features.Users.Commands.UpdateUser;
using Core.Domain.Identity;
using Core.Infrastructure.Identity;
using Core.Infrastructure.Persistence.Repositories;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>S4a: platform-unique usernames, sign-in by username or email, suggestions, restore guard.</summary>
[Collection("Integration")]
public sealed class UsernameTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string Password = "P@ssw0rd1234!";

    // ── Sign-in ───────────────────────────────────────────────────────────

    [Fact]
    public async Task Login_by_username_in_any_case_and_by_email_both_work()
    {
        var name = $"Maria{Uid()}";
        var user = await SeedUserAsync(name);

        foreach (var identifier in new[] { name, name.ToUpperInvariant(), name.ToLowerInvariant(), $"  {name} ", user.Email })
        {
            await using var ctx = AsAnon();
            var result = await ctx.Sender.Send(new LoginQuery(null, Password, identifier));
            Assert.True(result.IsSuccess, $"{identifier}: {result.Error?.Message}");
        }

        await using var legacy = AsAnon();
        Assert.True((await legacy.Sender.Send(new LoginQuery(user.Email, Password))).IsSuccess);
        Assert.True((await legacy.Sender.Send(new LoginQuery(user.Email, Password, "  "))).IsSuccess);
    }

    [Fact]
    public async Task Every_failed_login_is_the_identical_generic_401()
    {
        var name = $"bob{Uid()}";
        var user = await SeedUserAsync(name);
        var deleted = await SeedUserAsync($"gone{Uid()}", isDeleted: true);

        var failures = new List<Result<AuthTokenResponse>>();
        foreach (var (id, pw) in new[]
        {
            (name, "wrong-password"), (user.Email, "wrong-password"),
            ($"nobody{Uid()}", Password), ($"nobody{Uid()}@test.local", Password),
            (deleted.Username!, Password), (deleted.Email, Password),
        })
        {
            await using var ctx = AsAnon();
            failures.Add(await ctx.Sender.Send(new LoginQuery(null, pw, id)));
        }

        Assert.All(failures, f =>
        {
            Assert.False(f.IsSuccess);
            Assert.Equal(ErrorType.Unauthorized, f.Error.Type);
            Assert.Equal("Auth.InvalidCredentials", f.Error.Code);
            Assert.Equal("Invalid email or password.", f.Error.Message);
        });
    }

    [Fact]
    public async Task Login_http_accepts_identifier_and_the_legacy_email_property()
    {
        var name = $"http{Uid()}";
        var user = await SeedUserAsync(name);
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);

        var byIdentifier = await api.Client.PostAsJsonAsync("/api/v1/auth/login", new { identifier = name.ToUpperInvariant(), password = Password });
        var byEmail = await api.Client.PostAsJsonAsync("/api/v1/auth/login", new { email = user.Email, password = Password });
        var badUser = await api.Client.PostAsJsonAsync("/api/v1/auth/login", new { identifier = $"zz{Uid()}", password = Password });
        var badPw = await api.Client.PostAsJsonAsync("/api/v1/auth/login", new { identifier = name, password = "nope" });

        Assert.Equal(HttpStatusCode.OK, byIdentifier.StatusCode);
        Assert.Equal(HttpStatusCode.OK, byEmail.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, badUser.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, badPw.StatusCode);
        Assert.Equal(await badUser.Content.ReadAsStringAsync(), await badPw.Content.ReadAsStringAsync());
    }

    // ── Conflicts and suggestions ─────────────────────────────────────────

    [Fact]
    public async Task Create_conflict_is_case_insensitive_with_up_to_three_valid_free_suggestions()
    {
        var (workspace, admin) = await SeedPlatformAdminAsync();
        var name = $"Maria.K{Uid()}";
        await SeedUserAsync(name);
        await SeedUserAsync(name + "2");

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(NewCreate(workspace, name.ToLowerInvariant()));

        AssertTaken(result, name);
        Assert.StartsWith("This username is taken. Try: ", result.Error.Message);
        Assert.DoesNotContain(name + "2,", result.Error.Message);
    }

    [Fact]
    public async Task Update_conflict_is_case_insensitive_and_own_name_is_not_a_conflict()
    {
        var (workspace, admin) = await SeedPlatformAdminAsync();
        var taken = await SeedUserAsync($"Taken{Uid()}");
        var mine = await SeedUserAsync($"Mine{Uid()}");
        await using var ctx = As(admin.Id, admin.Email);

        var clash = await ctx.Sender.Send(NewUpdate(mine.Id, taken.Username!.ToUpperInvariant()));
        AssertTaken(clash, taken.Username);

        Assert.True((await ctx.Sender.Send(NewUpdate(mine.Id, mine.Username!))).IsSuccess);
        Assert.True((await ctx.Sender.Send(NewUpdate(mine.Id, mine.Username!.ToUpperInvariant()))).IsSuccess);
        await using var db = SeedDb();
        var row = await db.Users.AsNoTracking().SingleAsync(u => u.Id == mine.Id);
        Assert.Equal(mine.Username.ToUpperInvariant(), row.Username);
        Assert.Equal(mine.Username.ToLowerInvariant(), row.UsernameNormalized);
    }

    [Fact]
    public async Task Update_rejects_invalid_format()
    {
        var (_, admin) = await SeedPlatformAdminAsync();
        var target = await SeedUserAsync($"fmt{Uid()}");
        await using var ctx = As(admin.Id, admin.Email);

        var result = await ctx.Sender.Send(NewUpdate(target.Id, "has space"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Username.Invalid", result.Error.Code);
    }

    [Fact]
    public async Task Register_conflict_is_case_insensitive_and_reserved_names_are_refused()
    {
        var name = $"Reg{Uid()}";
        await SeedUserAsync(name);

        await using var ctx = AsAnon();
        var taken = await ctx.Sender.Send(new RegisterCommand($"r-{Uid()}@test.local", Password, null, null, name.ToUpperInvariant()));
        AssertTaken(taken, name);

        var reserved = await ctx.Sender.Send(new RegisterCommand($"r-{Uid()}@test.local", Password, null, null, "Admin"));
        Assert.False(reserved.IsSuccess);
        Assert.Equal("Username.Reserved", reserved.Error.Code);

        var invalid = await ctx.Sender.Send(new RegisterCommand($"r-{Uid()}@test.local", Password, null, null, "a b"));
        Assert.False(invalid.IsSuccess);
        Assert.Equal(ErrorType.Validation, invalid.Error.Type);

        var email = $"r-{Uid()}@test.local";
        var free = $"free{Uid()}";
        Assert.True((await ctx.Sender.Send(new RegisterCommand(email, Password, null, null, free))).IsSuccess);
        await using var db = SeedDb();
        Assert.Equal(free.ToLowerInvariant(), (await db.Users.SingleAsync(u => u.Email == email)).UsernameNormalized);
    }

    // ── Reserved ──────────────────────────────────────────────────────────

    [Fact]
    public async Task Platform_admin_may_create_and_set_a_reserved_name_and_a_workspace_admin_cannot_write_usernames_at_all()
    {
        var (workspace, platform) = await SeedPlatformAdminAsync();
        var (_, wsAdmin) = await SeedWorkspaceAdminAsync(workspace);
        var member = await SeedUserAsync($"mem{Uid()}", workspaceId: workspace.Id);

        await using (var ctx = As(wsAdmin.Id, wsAdmin.Email))
            Assert.Equal("Users.PlatformAdminOnly", (await ctx.Sender.Send(NewUpdate(member.Id, "support"))).Error.Code);

        await FreeNameAsync("owner");
        await FreeNameAsync("security");
        await using var pctx = As(platform.Id, platform.Email);
        Assert.True((await pctx.Sender.Send(NewCreate(workspace, "owner"))).IsSuccess);
        Assert.True((await pctx.Sender.Send(NewUpdate(member.Id, "Security"))).IsSuccess);
    }

    [Fact]
    public async Task ChangeInitialCredentials_reserved_name_only_for_a_platform_admin()
    {
        var plain = await SeedUserAsync($"seedplain{Uid()}", mustChange: true);
        await using (var ctx = As(plain.Id, plain.Email))
        {
            var refused = await ctx.Sender.Send(new ChangeInitialCredentialsCommand($"n-{Uid()}@test.local", "Webmaster", Password, "N3wP@ssw0rd!"));
            Assert.False(refused.IsSuccess);
            Assert.Equal("Username.Reserved", refused.Error.Code);
        }

        var platform = await SeedUserAsync($"seedpa{Uid()}", mustChange: true, platformAdmin: true);
        await FreeNameAsync("webmaster");
        await using var pctx = As(platform.Id, platform.Email);
        var ok = await pctx.Sender.Send(new ChangeInitialCredentialsCommand($"n-{Uid()}@test.local", "Webmaster", Password, "N3wP@ssw0rd!"));
        Assert.True(ok.IsSuccess, ok.Error?.Message);
    }

    [Fact]
    public async Task ChangeInitialCredentials_refuses_a_taken_name()
    {
        var other = await SeedUserAsync($"holder{Uid()}");
        var flagged = await SeedUserAsync($"flag{Uid()}", mustChange: true);
        await using var ctx = As(flagged.Id, flagged.Email);

        var result = await ctx.Sender.Send(new ChangeInitialCredentialsCommand($"n-{Uid()}@test.local", other.Username!.ToUpperInvariant(), Password, "N3wP@ssw0rd!"));

        AssertTaken(result, other.Username);
    }

    // ── Delete frees the name; restore guard ──────────────────────────────

    [Fact]
    public async Task Deleted_users_name_is_reusable_and_restoring_then_conflicts()
    {
        var (workspace, admin) = await SeedPlatformAdminAsync();
        var name = $"Reuse{Uid()}";
        var gone = await SeedUserAsync(name, isDeleted: true);

        await using var ctx = As(admin.Id, admin.Email);
        var created = await ctx.Sender.Send(NewCreate(workspace, name.ToUpperInvariant()));
        Assert.True(created.IsSuccess, created.Error?.Message);

        var restore = await ctx.Sender.Send(new RestoreUserCommand(gone.Id));
        Assert.False(restore.IsSuccess);
        Assert.Equal(ErrorType.Conflict, restore.Error.Type);
        Assert.Equal("Username.Taken", restore.Error.Code);

        await using var db = SeedDb();
        Assert.True((await db.Users.AsNoTracking().SingleAsync(u => u.Id == gone.Id)).IsDeleted);
    }

    [Fact]
    public async Task Restore_succeeds_when_the_name_is_still_free()
    {
        var (_, admin) = await SeedPlatformAdminAsync();
        var gone = await SeedUserAsync($"Back{Uid()}", isDeleted: true);

        await using var ctx = As(admin.Id, admin.Email);
        Assert.True((await ctx.Sender.Send(new RestoreUserCommand(gone.Id))).IsSuccess);
    }

    // ── Races (database is the final guard) ───────────────────────────────

    [Fact]
    public async Task Parallel_creates_of_the_same_name_one_wins_the_other_gets_409()
    {
        var (workspace, admin) = await SeedPlatformAdminAsync();
        var name = $"Race{Uid()}";

        var results = await Task.WhenAll(Enumerable.Range(0, 2).Select(async i =>
        {
            await using var ctx = As(admin.Id, admin.Email);
            return await ctx.Sender.Send(NewCreate(workspace, i == 0 ? name : name.ToUpperInvariant()));
        }));

        Assert.Single(results, r => r.IsSuccess);
        var loser = Assert.Single(results, r => !r.IsSuccess);
        Assert.Equal(ErrorType.Conflict, loser.Error.Type);
        Assert.Equal("Username.Taken", loser.Error.Code);
    }

    [Fact]
    public async Task A_lost_race_on_the_unique_index_becomes_the_same_409_with_suggestions()
    {
        var name = $"Idx{Uid()}";
        await using var first = SeedDb();
        await using var second = SeedDb();
        first.Users.Add(NewUser(name));
        second.Users.Add(NewUser(name.ToUpperInvariant()));

        var repo1 = new UserRepository(first, NullLogger<UserRepository>.Instance, new Core.Infrastructure.Caching.NoOpAuthCache());
        var repo2 = new UserRepository(second, NullLogger<UserRepository>.Instance, new Core.Infrastructure.Caching.NoOpAuthCache());
        Assert.True((await repo1.SaveChangesAsUsernameResultAsync(name)).IsSuccess);
        var lost = await repo2.SaveChangesAsUsernameResultAsync(name.ToUpperInvariant());

        AssertTaken(lost, name);
        Assert.Contains("Try: ", lost.Error.Message);
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private static void AssertTaken(Result result, string requested)
    {
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        Assert.Equal("Username.Taken", result.Error.Code);
        var marker = "Try: ";
        var idx = result.Error.Message.IndexOf(marker, StringComparison.Ordinal);
        if (idx < 0) return;
        var suggestions = result.Error.Message[(idx + marker.Length)..].TrimEnd('.').Split(", ");
        Assert.InRange(suggestions.Length, 1, 3);
        Assert.All(suggestions, s =>
        {
            Assert.Null(UsernameRules.Validate(s, false));
            Assert.NotEqual(requested.ToLowerInvariant(), s.ToLowerInvariant());
        });
    }

    private static void AssertTaken<T>(Result<T> result, string requested) => AssertTaken((Result)result, requested);

    private static CreateUserCommand NewCreate(Workspace workspace, string username) =>
        new($"c-{Guid.NewGuid():N}@test.local", Password, "N", null, UserRoleId, workspace.Id, null, username);

    private static UpdateUserCommand NewUpdate(Guid id, string username) =>
        new(id, null, null, null, null, null, null, username, null, null, null, null);

    private static User NewUser(string? username, bool isDeleted = false, bool mustChange = false, bool platformAdmin = false)
    {
        var id = Guid.NewGuid();
        return new User
        {
            Id = id,
            Email = $"u-{Uid()}@test.local",
            Username = username,
            PasswordHash = new PasswordHasher().HashPassword(Password),
            IsActive = true,
            IsDeleted = isDeleted,
            EmailVerified = true,
            MustChangeCredentials = mustChange,
            IsPlatformAdmin = platformAdmin,
            Mfa = new MfaSettings { UserId = id },
            Notifications = new NotificationSettings { UserId = id },
        };
    }

    private async Task<User> SeedUserAsync(string? username, bool isDeleted = false, bool mustChange = false, bool platformAdmin = false, Guid? workspaceId = null)
    {
        var user = NewUser(username, isDeleted, mustChange, platformAdmin);
        await using var db = SeedDb();
        var ws = workspaceId ?? Guid.NewGuid();
        if (workspaceId is null) db.Workspaces.Add(new Workspace { Id = ws, Name = $"ws-{Uid()}" });
        user.LastWorkspaceId = ws;
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = user.Id, WorkspaceId = ws,
            RoleId = platformAdmin ? AdminRoleId : UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return user;
    }

    private async Task<(Workspace Workspace, User Admin)> SeedPlatformAdminAsync()
    {
        var user = await SeedUserAsync($"pa{Uid()}", platformAdmin: true);
        await using var db = SeedDb();
        return (await db.Workspaces.AsNoTracking().SingleAsync(w => w.Id == user.LastWorkspaceId), user);
    }

    private async Task<(Workspace Workspace, User Admin)> SeedWorkspaceAdminAsync(Workspace workspace)
    {
        var user = NewUser($"wa{Uid()}");
        user.LastWorkspaceId = workspace.Id;
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = user.Id, WorkspaceId = workspace.Id,
            RoleId = AdminRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return (workspace, user);
    }

    /// <summary>The shared database persists across tests: clear any earlier holder of a reserved test name.</summary>
    private async Task FreeNameAsync(string name)
    {
        await using var db = SeedDb();
        var normalized = UsernameRules.Normalize(name);
        await db.Users.Where(u => u.UsernameNormalized == normalized && !u.IsDeleted)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.IsDeleted, true));
    }
}
