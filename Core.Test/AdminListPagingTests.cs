using Core.Application.Common.Paging;
using Core.Application.Features.ApiKeys.Queries.GetApiKeys;
using Core.Application.Features.Roles.Queries.GetRoles;
using Core.Application.Features.Workspaces.Queries.GetWorkspaceAssignableRoles;
using Core.Application.Features.Workspaces.Queries.GetWorkspaceInvites;
using Core.Application.Features.Workspaces.Queries.GetWorkspaceMembers;
using Core.Application.Features.Workspaces.Queries.GetWorkspaces;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Server-side paging of the admin lists that used to be returned whole behind hard ceilings (workspaces, workspace
/// members, roles, open invites, API keys): page and page size with a maximum, the total count, a stable order that
/// never repeats or drops a row between pages, and the optional search on the lists that have one.
/// </summary>
[Collection("Integration")]
public sealed class AdminListPagingTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    // ── Normalisation ─────────────────────────────────────────────────────────

    /// <summary>A missing or non-positive page falls back to 1, a missing page size to the default, an oversized one is clamped.</summary>
    [Theory]
    [InlineData(0, 0, 1, 50)]
    [InlineData(-3, -1, 1, 50)]
    [InlineData(2, 10, 2, 10)]
    [InlineData(1, 5000, 1, 100)]
    public void PageRequest_normalises_page_and_page_size(int page, int pageSize, int expectedPage, int expectedSize)
    {
        var request = PageRequest.From(page, pageSize);

        Assert.Equal(expectedPage, request.Page);
        Assert.Equal(expectedSize, request.PageSize);
        Assert.Equal((expectedPage - 1) * expectedSize, request.Skip);
    }

    /// <summary>A search term is trimmed, a blank one means no search, and a very long one is cut.</summary>
    [Fact]
    public void PageRequest_normalises_the_search_term()
    {
        Assert.Null(PageRequest.NormalizeSearch(null));
        Assert.Null(PageRequest.NormalizeSearch("   "));
        Assert.Equal("acme", PageRequest.NormalizeSearch("  acme "));
        Assert.Equal(100, PageRequest.NormalizeSearch(new string('x', 500))!.Length);
    }

    /// <summary>A huge page number gives an offset past the end, never a negative one or a wrap to an earlier page.</summary>
    [Theory]
    [InlineData(int.MaxValue, 1, int.MaxValue - 1)]
    [InlineData(int.MaxValue, 100, int.MaxValue)]
    [InlineData(42_949_674, 100, int.MaxValue)] // wraps to offset 4 in 32-bit arithmetic
    public void PageRequest_skip_never_overflows(int page, int pageSize, int expectedSkip)
    {
        Assert.Equal(expectedSkip, PageRequest.From(page, pageSize).Skip);
    }

    // ── Open invites ──────────────────────────────────────────────────────────

    /// <summary>Open invites come back page by page: right sizes, the total, no row twice, none missing, and an empty page past the end.</summary>
    [Fact]
    public async Task Invites_are_paged_with_a_total_and_a_stable_order()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        var seeded = new HashSet<Guid>();
        await using (var db = SeedDb())
        {
            for (var i = 0; i < 7; i++)
            {
                var invite = new WorkspaceInvite
                {
                    Id = Guid.NewGuid(), WorkspaceId = workspaceId, Email = $"p{i}-{Uid()}@test.local", RoleId = UserRoleId,
                    InvitedByUserId = adminId, TokenHash = $"hash-{Guid.NewGuid()}", ExpiresAt = DateTimeOffset.UtcNow.AddDays(3),
                };
                seeded.Add(invite.Id);
                db.WorkspaceInvites.Add(invite);
            }

            await db.SaveChangesAsync();
        }

        await using var ctx = As(adminId);
        var seen = new List<Guid>();
        foreach (var (page, expectedCount) in new[] { (1, 3), (2, 3), (3, 1), (4, 0) })
        {
            var result = await ctx.Sender.Send(new GetWorkspaceInvitesQuery(workspaceId, page, 3));
            Assert.True(result.IsSuccess, result.Error?.Message);
            Assert.Equal(7, result.Value!.TotalCount);
            Assert.Equal(3, result.Value.TotalPages);
            Assert.Equal(page, result.Value.Page);
            Assert.Equal(expectedCount, result.Value.Items.Count);
            seen.AddRange(result.Value.Items.Select(i => i.Id));
        }

        Assert.Equal(7, seen.Count);
        Assert.Equal(seeded, seen.ToHashSet());
    }

    /// <summary>An oversized page size is clamped to the maximum instead of reading everything.</summary>
    [Fact]
    public async Task An_oversized_page_size_is_clamped_to_the_maximum()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();

        await using var ctx = As(adminId);
        var result = await ctx.Sender.Send(new GetWorkspaceInvitesQuery(workspaceId, 1, 100_000));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(PageRequest.MaxPageSize, result.Value!.PageSize);
    }

    /// <summary>The largest page number on a real query answers an empty page with the right total.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    public async Task The_largest_page_number_is_an_empty_page_with_the_total(int pageSize)
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();

        await using var ctx = As(adminId);
        var result = await ctx.Sender.Send(new GetWorkspaceMembersQuery(workspaceId, int.MaxValue, pageSize));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Empty(result.Value!.Items);
        Assert.Equal(1, result.Value.TotalCount);
    }

    // ── API keys ──────────────────────────────────────────────────────────────

    /// <summary>API keys (any state) are paged newest first with the total, and the pages together are exactly the keys of the workspace.</summary>
    [Fact]
    public async Task Api_keys_are_paged_with_a_total()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        var seeded = new HashSet<Guid>();
        await using (var db = SeedDb())
        {
            for (var i = 0; i < 5; i++)
            {
                var key = new ApiKey
                {
                    Id = Guid.NewGuid(), WorkspaceId = workspaceId, Name = $"k{i}", Prefix = $"wsk_{Uid()}",
                    KeyHash = $"hash-{Guid.NewGuid():N}", Scopes = "activity.read", CreatedByUserId = adminId,
                };
                seeded.Add(key.Id);
                db.ApiKeys.Add(key);
            }

            await db.SaveChangesAsync();
        }

        await using var ctx = As(adminId, workspaceId: workspaceId);
        var first = await ctx.Sender.Send(new GetApiKeysQuery(1, 2));
        var second = await ctx.Sender.Send(new GetApiKeysQuery(2, 2));
        var third = await ctx.Sender.Send(new GetApiKeysQuery(3, 2));

        Assert.True(first.IsSuccess, first.Error?.Message);
        Assert.Equal(5, first.Value!.TotalCount);
        Assert.Equal(3, first.Value.TotalPages);
        Assert.Equal([2, 2, 1], new[] { first.Value.Items.Count, second.Value!.Items.Count, third.Value!.Items.Count });
        var ids = first.Value.Items.Concat(second.Value.Items).Concat(third.Value.Items).Select(k => k.Id).ToList();
        Assert.Equal(seeded, ids.ToHashSet());
        Assert.Equal(5, ids.Distinct().Count());
    }

    // ── Workspace members ─────────────────────────────────────────────────────

    /// <summary>Members are paged, and the search matches name or email without leaking members of another workspace.</summary>
    [Fact]
    public async Task Members_are_paged_and_searchable()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        var token = Uid();
        for (var i = 0; i < 4; i++)
            await SeedMemberAsync(workspaceId, $"Zed{token}{i}", $"zed{token}{i}@test.local");
        var (_, otherWorkspaceId) = await SeedAdminWorkspaceAsync();
        await SeedMemberAsync(otherWorkspaceId, $"Zed{token}x", $"zed{token}x@test.local");

        await using var ctx = As(adminId);
        var all = await ctx.Sender.Send(new GetWorkspaceMembersQuery(workspaceId, 1, 2));
        Assert.True(all.IsSuccess, all.Error?.Message);
        Assert.Equal(5, all.Value!.TotalCount); // the admin plus four members
        Assert.Equal(2, all.Value.Items.Count);
        Assert.Equal(3, all.Value.TotalPages);

        var byName = await ctx.Sender.Send(new GetWorkspaceMembersQuery(workspaceId, 1, 50, $"zed{token}"));
        Assert.Equal(4, byName.Value!.TotalCount);
        Assert.All(byName.Value.Items, m => Assert.StartsWith($"Zed{token}", m.FirstName));

        var byEmail = await ctx.Sender.Send(new GetWorkspaceMembersQuery(workspaceId, 1, 50, $"ZED{token}2@TEST"));
        Assert.Equal("Zed" + token + "2", Assert.Single(byEmail.Value!.Items).FirstName);

        var none = await ctx.Sender.Send(new GetWorkspaceMembersQuery(workspaceId, 1, 50, "no-such-person-" + token));
        Assert.Equal(0, none.Value!.TotalCount);
    }

    /// <summary>A plain member still cannot list members, paged or not.</summary>
    [Fact]
    public async Task Members_list_stays_admin_only()
    {
        var (_, workspaceId) = await SeedAdminWorkspaceAsync();
        var memberId = await SeedMemberAsync(workspaceId, "Plain", $"plain-{Uid()}@test.local");

        await using var ctx = As(memberId);
        var result = await ctx.Sender.Send(new GetWorkspaceMembersQuery(workspaceId, 1, 10));

        Assert.False(result.IsSuccess);
        Assert.Equal("Workspace.NotAdmin", result.Error!.Code);
    }

    // ── Workspaces ────────────────────────────────────────────────────────────

    /// <summary>A platform admin pages through all workspaces; a search narrows the total, and ordering is by name.</summary>
    [Fact]
    public async Task Platform_admin_workspaces_are_paged_and_searchable()
    {
        var platformAdminId = await SeedPlatformAdminAsync();
        var token = Uid();
        await using (var db = SeedDb())
        {
            for (var i = 0; i < 5; i++)
                db.Workspaces.Add(new Workspace { Id = Guid.NewGuid(), Name = $"Pg{token}-{i}" });
            await db.SaveChangesAsync();
        }

        await using var ctx = As(platformAdminId);
        var names = new List<string>();
        for (var page = 1; page <= 3; page++)
        {
            var result = await ctx.Sender.Send(new GetWorkspacesQuery(page, 2, $"pg{token}"));
            Assert.True(result.IsSuccess, result.Error?.Message);
            Assert.Equal(5, result.Value!.TotalCount);
            Assert.Equal(3, result.Value.TotalPages);
            names.AddRange(result.Value.Items.Select(w => w.Name));
        }

        Assert.Equal(Enumerable.Range(0, 5).Select(i => $"Pg{token}-{i}"), names);
    }

    /// <summary>The LIKE wildcards typed into the search are searched for literally, not used as wildcards.</summary>
    [Fact]
    public async Task Search_treats_like_wildcards_literally()
    {
        var platformAdminId = await SeedPlatformAdminAsync();
        var token = Uid();
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(new Workspace { Id = Guid.NewGuid(), Name = $"Plain {token}" });
            db.Workspaces.Add(new Workspace { Id = Guid.NewGuid(), Name = $"Rate 100%{token}" });
            await db.SaveChangesAsync();
        }

        await using var ctx = As(platformAdminId);
        var percent = await ctx.Sender.Send(new GetWorkspacesQuery(1, 50, $"%{token}"));
        var underscore = await ctx.Sender.Send(new GetWorkspacesQuery(1, 50, $"_{token}"));

        Assert.Equal("Rate 100%" + token, Assert.Single(percent.Value!.Items).Name);
        Assert.Empty(underscore.Value!.Items);
    }

    /// <summary>A non-platform caller is paged over their own memberships only, never other workspaces.</summary>
    [Fact]
    public async Task Member_workspaces_are_paged_over_their_own_memberships_only()
    {
        var (adminId, ownWorkspaceId) = await SeedAdminWorkspaceAsync();
        await SeedAdminWorkspaceAsync(); // somebody else's workspace

        await using var ctx = As(adminId);
        var result = await ctx.Sender.Send(new GetWorkspacesQuery(1, 10));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(1, result.Value!.TotalCount);
        Assert.Equal(ownWorkspaceId, Assert.Single(result.Value.Items).Id);
    }

    // ── Roles ─────────────────────────────────────────────────────────────────

    /// <summary>Roles are paged by level then name and searchable by name.</summary>
    [Fact]
    public async Task Roles_are_paged_and_searchable()
    {
        var platformAdminId = await SeedPlatformAdminAsync();
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"R-{Uid()}" };
        var token = Uid();
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(workspace);
            for (var i = 0; i < 5; i++)
                db.Roles.Add(new Role { Id = Guid.NewGuid(), Name = $"Role{token}-{i}", Level = 3, WorkspaceId = workspace.Id });
            await db.SaveChangesAsync();
        }

        await using var ctx = As(platformAdminId);
        var names = new List<string>();
        for (var page = 1; page <= 3; page++)
        {
            var result = await ctx.Sender.Send(new GetRolesQuery(page, 2, $"role{token}"));
            Assert.True(result.IsSuccess, result.Error?.Message);
            Assert.Equal(5, result.Value!.TotalCount);
            names.AddRange(result.Value.Items.Select(r => r.Name));
        }

        Assert.Equal(Enumerable.Range(0, 5).Select(i => $"Role{token}-{i}"), names);
    }

    /// <summary>The assignable-roles list answers the same page envelope, with the global roles plus the workspace's own.</summary>
    [Fact]
    public async Task Assignable_roles_use_the_page_envelope()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        await using (var db = SeedDb())
        {
            db.Roles.Add(new Role { Id = Guid.NewGuid(), Name = $"Own-{Uid()}", Level = 3, WorkspaceId = workspaceId });
            await db.SaveChangesAsync();
        }

        await using var ctx = As(adminId);
        var first = await ctx.Sender.Send(new GetWorkspaceAssignableRolesQuery(workspaceId, 1, 1));
        var all = await ctx.Sender.AllAsync(p => new GetWorkspaceAssignableRolesQuery(workspaceId, p, 1));

        Assert.True(first.IsSuccess, first.Error?.Message);
        Assert.Single(first.Value!.Items);
        Assert.True(first.Value.TotalCount >= 3); // Admin, User and the workspace's own role
        Assert.Equal(first.Value.TotalCount, all.Count);
    }

    // ── Seed helpers ──────────────────────────────────────────────────────────

    private async Task<Guid> SeedPlatformAdminAsync()
    {
        var userId = Guid.NewGuid();
        await using var db = SeedDb();
        db.Users.Add(new User
        {
            Id = userId, Email = $"pa-{Uid()}@test.local", FirstName = "Platform", PasswordHash = "x",
            IsPlatformAdmin = true, IsActive = true, EmailVerified = true,
            Mfa = new MfaSettings { UserId = userId }, Notifications = new NotificationSettings { UserId = userId },
        });
        await db.SaveChangesAsync();
        return userId;
    }

    private async Task<Guid> SeedMemberAsync(Guid workspaceId, string firstName, string email)
    {
        var userId = Guid.NewGuid();
        await using var db = SeedDb();
        db.Users.Add(new User
        {
            Id = userId, Email = email, FirstName = firstName, PasswordHash = "x", LastWorkspaceId = workspaceId, IsActive = true,
            Mfa = new MfaSettings { UserId = userId }, Notifications = new NotificationSettings { UserId = userId },
        });
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = userId, WorkspaceId = workspaceId, RoleId = UserRoleId,
            IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return userId;
    }

    private async Task<(Guid AdminId, Guid WorkspaceId)> SeedAdminWorkspaceAsync()
    {
        var workspaceId = Guid.NewGuid();
        var adminId = Guid.NewGuid();

        await using var db = SeedDb();
        db.Workspaces.Add(new Workspace { Id = workspaceId, Name = $"Workspace-{Uid()}" });
        db.Users.Add(new User
        {
            Id = adminId, Email = $"admin-{Uid()}@test.local", FirstName = "Admin", PasswordHash = "x",
            LastWorkspaceId = workspaceId, IsActive = true, EmailVerified = true,
            Mfa = new MfaSettings { UserId = adminId }, Notifications = new NotificationSettings { UserId = adminId },
        });
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = adminId, WorkspaceId = workspaceId, RoleId = AdminRoleId,
            IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return (adminId, workspaceId);
    }
}
