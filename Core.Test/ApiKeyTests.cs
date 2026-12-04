using System.Security.Cryptography;
using System.Text;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Features.ApiKeys;
using Core.Application.Features.ApiKeys.Commands.CreateApiKey;
using Core.Application.Features.ApiKeys.Commands.RevokeApiKey;
using Core.Application.Features.ApiKeys.Queries.GetApiKeys;
using Core.Application.Features.ApiKeys.Queries.GetApiKeyScopes;
using Core.Application.Features.ApiKeys.Queries.GetCurrentApiKey;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Core.Test;

/// <summary>
/// Plan.md Phase 13: per-workspace API keys. Handler-level tests (no HTTP): creation and one-time reveal, hashing at
/// rest, admin-only management, revocation, and what a key can be once resolved into a caller context — never more than
/// its scopes and its creator's live rights, never an admin or a platform admin.
/// </summary>
[Collection("Integration")]
public sealed class ApiKeyTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string ActivityRead = "activity.read";
    private const string ChangelogRead = "changelog.read";

    /// <summary>An admin mints a key: the plaintext is returned once in the right shape and only its SHA-256 hash is stored.</summary>
    [Fact]
    public async Task Admin_creates_a_key_and_only_the_hash_is_stored()
    {
        var (adminId, _, workspaceId) = await SeedWorkspaceAsync();

        await using var ctx = As(adminId, workspaceId: workspaceId);
        var created = await ctx.Sender.Send(new CreateApiKeyCommand("Billing sync", [ActivityRead, ChangelogRead], 30));

        Assert.True(created.IsSuccess, created.Error?.Message);
        var key = created.Value!.Key;
        Assert.True(ApiKeyFormat.IsWellFormed(key));
        Assert.StartsWith(created.Value.ApiKey.Prefix, key);
        Assert.Equal("Active", created.Value.ApiKey.Status);

        await using var db = SeedDb();
        var row = await db.ApiKeys.AsNoTracking().SingleAsync(k => k.Id == created.Value.ApiKey.Id);
        Assert.Equal(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key))), row.KeyHash);
        Assert.Equal(workspaceId, row.WorkspaceId);
        Assert.Equal(adminId, row.CreatedByUserId);
        Assert.NotNull(row.ExpiresAt);
        Assert.DoesNotContain(key, row.Name + row.Prefix + row.KeyHash + row.Scopes);
        Assert.Equal(12, row.Prefix.Length);
    }

    /// <summary>The list shows each key's status, prefix and creator but never the key or its hash; creation and revocation are activity-logged without the key.</summary>
    [Fact]
    public async Task List_never_exposes_the_key_and_creation_is_activity_logged_without_it()
    {
        var (adminId, _, workspaceId) = await SeedWorkspaceAsync();

        await using var ctx = As(adminId, workspaceId: workspaceId);
        var created = (await ctx.Sender.Send(new CreateApiKeyCommand("CI", [ChangelogRead], null))).Value!;
        await ctx.Sender.Send(new RevokeApiKeyCommand(created.ApiKey.Id));
        var list = await ctx.Sender.Send(new GetApiKeysQuery());

        Assert.True(list.IsSuccess, list.Error?.Message);
        var item = Assert.Single(list.Value!.Items);
        Assert.Equal("Revoked", item.Status);
        Assert.Equal(created.ApiKey.Prefix, item.Prefix);
        Assert.Equal("Admin", item.CreatedByName);
        Assert.DoesNotContain(created.Key, System.Text.Json.JsonSerializer.Serialize(list.Value));

        await using var db = SeedDb();
        var logs = await db.ActivityLogs.Where(a => a.EntityType == "ApiKey" && a.EntityId == created.ApiKey.Id).ToListAsync();
        Assert.Contains(logs, l => l.Action == "Created");
        Assert.Contains(logs, l => l.Action == "Revoked");
        Assert.All(logs, l => Assert.DoesNotContain(created.Key, l.Metadata ?? string.Empty));
    }

    /// <summary>A plain member (non-admin) can neither create, list, see scopes nor revoke keys.</summary>
    [Fact]
    public async Task Non_admin_member_cannot_manage_keys()
    {
        var (adminId, memberId, workspaceId) = await SeedWorkspaceAsync();
        Guid keyId;
        await using (var admin = As(adminId, workspaceId: workspaceId))
            keyId = (await admin.Sender.Send(new CreateApiKeyCommand("k", [ChangelogRead], null))).Value!.ApiKey.Id;

        await using var ctx = As(memberId, workspaceId: workspaceId);
        var create = await ctx.Sender.Send(new CreateApiKeyCommand("nope", [ChangelogRead], null));
        var list = await ctx.Sender.Send(new GetApiKeysQuery());
        var scopes = await ctx.Sender.Send(new GetApiKeyScopesQuery());
        var revoke = await ctx.Sender.Send(new RevokeApiKeyCommand(keyId));

        Assert.Equal("Workspace.NotAdmin", create.Error!.Code);
        Assert.Equal("Workspace.NotAdmin", list.Error!.Code);
        Assert.Equal("Workspace.NotAdmin", scopes.Error!.Code);
        Assert.Equal("Workspace.NotAdmin", revoke.Error!.Code);
    }

    /// <summary>Only the read-only allow-list can be a scope: anything else (user management, roles, notifications, unknown) is a validation error.</summary>
    [Theory]
    [InlineData("users.manage")]
    [InlineData("users.create")]
    [InlineData("roles.manage")]
    [InlineData("notifications.manage")]
    [InlineData("changelog.write")]
    [InlineData("made.up")]
    public async Task A_scope_outside_the_allow_list_is_rejected(string scope)
    {
        var (adminId, _, workspaceId) = await SeedWorkspaceAsync();

        await using var ctx = As(adminId, workspaceId: workspaceId);
        var result = await ctx.Sender.Send(new CreateApiKeyCommand("bad", [scope], null));

        Assert.False(result.IsSuccess);
        Assert.Equal(Core.Application.Common.ErrorType.Validation, result.Error!.Type);
    }

    /// <summary>Name, scope list and expiry are validated.</summary>
    [Fact]
    public async Task Invalid_name_empty_scopes_and_out_of_range_expiry_are_rejected()
    {
        var (adminId, _, workspaceId) = await SeedWorkspaceAsync();

        await using var ctx = As(adminId, workspaceId: workspaceId);
        Assert.False((await ctx.Sender.Send(new CreateApiKeyCommand("", [ChangelogRead], null))).IsSuccess);
        Assert.False((await ctx.Sender.Send(new CreateApiKeyCommand(new string('x', 101), [ChangelogRead], null))).IsSuccess);
        Assert.False((await ctx.Sender.Send(new CreateApiKeyCommand("n", [], null))).IsSuccess);
        Assert.False((await ctx.Sender.Send(new CreateApiKeyCommand("n", [ChangelogRead], 0))).IsSuccess);
        Assert.False((await ctx.Sender.Send(new CreateApiKeyCommand("n", [ChangelogRead], 731))).IsSuccess);
    }

    /// <summary>A workspace holds at most 25 live keys; revoking one frees a slot.</summary>
    [Fact]
    public async Task A_workspace_cannot_exceed_the_active_key_limit()
    {
        var (adminId, _, workspaceId) = await SeedWorkspaceAsync();

        await using var ctx = As(adminId, workspaceId: workspaceId);
        Guid first = Guid.Empty;
        for (var i = 0; i < CreateApiKeyCommandHandler.MaxActiveKeysPerWorkspace; i++)
        {
            var ok = await ctx.Sender.Send(new CreateApiKeyCommand($"k{i}", [ChangelogRead], null));
            Assert.True(ok.IsSuccess, ok.Error?.Message);
            if (i == 0) first = ok.Value!.ApiKey.Id;
        }

        var over = await ctx.Sender.Send(new CreateApiKeyCommand("one too many", [ChangelogRead], null));
        Assert.Equal("ApiKey.LimitReached", over.Error!.Code);

        await ctx.Sender.Send(new RevokeApiKeyCommand(first));
        Assert.True((await ctx.Sender.Send(new CreateApiKeyCommand("fits again", [ChangelogRead], null))).IsSuccess);
    }

    /// <summary>Many parallel creates never push the workspace past its active-key limit: exactly the limit succeed, the rest get <c>ApiKey.LimitReached</c>.</summary>
    [Fact]
    public async Task Parallel_creates_never_exceed_the_active_key_limit()
    {
        var (adminId, _, workspaceId) = await SeedWorkspaceAsync();

        var results = await Task.WhenAll(Enumerable.Range(0, CreateApiKeyCommandHandler.MaxActiveKeysPerWorkspace + 15).Select(async i =>
        {
            await using var ctx = As(adminId, workspaceId: workspaceId);
            return await ctx.Sender.Send(new CreateApiKeyCommand($"p{i}", [ChangelogRead], null));
        }));

        Assert.Equal(CreateApiKeyCommandHandler.MaxActiveKeysPerWorkspace, results.Count(r => r.IsSuccess));
        Assert.All(results.Where(r => !r.IsSuccess), r => Assert.Equal("ApiKey.LimitReached", r.Error!.Code));
        await using var db = SeedDb();
        Assert.Equal(CreateApiKeyCommandHandler.MaxActiveKeysPerWorkspace, await db.ApiKeys.CountAsync(k => k.WorkspaceId == workspaceId));
    }

    /// <summary>Revoking marks the key, a second revoke is a conflict, and another workspace's key id is simply not found.</summary>
    [Fact]
    public async Task Revoke_is_scoped_to_the_workspace_and_not_repeatable()
    {
        var (adminA, _, workspaceA) = await SeedWorkspaceAsync();
        var (adminB, _, workspaceB) = await SeedWorkspaceAsync();
        Guid keyA;
        await using (var a = As(adminA, workspaceId: workspaceA))
            keyA = (await a.Sender.Send(new CreateApiKeyCommand("A", [ChangelogRead], null))).Value!.ApiKey.Id;

        await using (var b = As(adminB, workspaceId: workspaceB))
        {
            var foreign = await b.Sender.Send(new RevokeApiKeyCommand(keyA));
            Assert.Equal("ApiKey.NotFound", foreign.Error!.Code);
            Assert.Empty((await b.Sender.Send(new GetApiKeysQuery())).Value!.Items);
        }

        await using (var a = As(adminA, workspaceId: workspaceA))
        {
            Assert.True((await a.Sender.Send(new RevokeApiKeyCommand(keyA))).IsSuccess);
            Assert.Equal("ApiKey.AlreadyRevoked", (await a.Sender.Send(new RevokeApiKeyCommand(keyA))).Error!.Code);
        }

        await using var db = SeedDb();
        var row = await db.ApiKeys.AsNoTracking().SingleAsync(k => k.Id == keyA);
        Assert.NotNull(row.RevokedAt);
        Assert.Equal(adminA, row.RevokedByUserId);
    }

    /// <summary>Creating a key is refused inside a support session (the marker behavior), even for the platform admin acting as an Admin role.</summary>
    [Fact]
    public async Task A_support_session_cannot_create_a_key()
    {
        var (_, _, workspaceId) = await SeedWorkspaceAsync();
        var saId = await SeedPlatformAdminAsync();

        await using var ctx = AsSupportSession(saId, "sa@test.local", workspaceId, AdminRoleId);
        var result = await ctx.Sender.Send(new CreateApiKeyCommand("k", [ChangelogRead], null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.SupportSessionRestricted", result.Error!.Code);
    }

    /// <summary>The apiKeys feature gates creation and listing but never revocation: switching it off must not stop an admin from killing a key.</summary>
    [Fact]
    public async Task Feature_off_blocks_create_and_list_but_not_revoke()
    {
        var (adminId, _, workspaceId) = await SeedWorkspaceAsync();
        Guid keyId;
        await using (var ctx = As(adminId, workspaceId: workspaceId))
            keyId = (await ctx.Sender.Send(new CreateApiKeyCommand("k", [ChangelogRead], null))).Value!.ApiKey.Id;

        await SetPlatformFeatureAsync(FeatureRegistry.Keys.ApiKeys, false);
        try
        {
            await using var ctx = As(adminId, workspaceId: workspaceId);
            Assert.Equal("Feature.Disabled", (await ctx.Sender.Send(new CreateApiKeyCommand("k2", [ChangelogRead], null))).Error!.Code);
            Assert.Equal("Feature.Disabled", (await ctx.Sender.Send(new GetApiKeysQuery())).Error!.Code);
            Assert.True((await ctx.Sender.Send(new RevokeApiKeyCommand(keyId))).IsSuccess);
        }
        finally
        {
            await ResetFeatureSwitchesAsync();
        }
    }

    /// <summary>A valid key resolves to a caller context bound to its workspace with exactly its scopes: not a platform admin, no role, no email, least-privileged level.</summary>
    [Fact]
    public async Task A_key_resolves_to_a_limited_caller_context()
    {
        var (adminId, _, workspaceId) = await SeedWorkspaceAsync();
        var (keyId, _) = await MintAsync(adminId, workspaceId, [ChangelogRead]);

        await using var ctx = AsApiKey(adminId, workspaceId, keyId);
        var caller = (await ctx.Get<ICallerContextService>().GetAsync()).Value!;

        Assert.True(caller.IsApiKey);
        Assert.False(caller.IsPlatformAdmin);
        Assert.Equal(workspaceId, caller.WorkspaceId);
        Assert.Equal(Guid.Empty, caller.RoleId);
        Assert.Null(caller.Email);
        Assert.True(caller.RoleLevel > 1000);
        Assert.Equal([ChangelogRead], caller.PermissionNames.ToArray());
    }

    /// <summary>Even a key minted by a platform admin never becomes one: scopes stay the allow-list subset, platform-only handlers refuse it.</summary>
    [Fact]
    public async Task A_key_minted_by_a_platform_admin_is_still_not_a_platform_admin()
    {
        var (adminId, _, workspaceId) = await SeedWorkspaceAsync();
        await using (var db = SeedDb())
        {
            (await db.Users.SingleAsync(u => u.Id == adminId)).IsPlatformAdmin = true;
            await db.SaveChangesAsync();
        }
        var (keyId, _) = await MintAsync(adminId, workspaceId, [ActivityRead, ChangelogRead]);

        await using var ctx = AsApiKey(adminId, workspaceId, keyId);
        var caller = (await ctx.Get<ICallerContextService>().GetAsync()).Value!;

        Assert.False(caller.IsPlatformAdmin);
        Assert.Equal(2, caller.PermissionNames.Count);
        Assert.DoesNotContain("users.manage", caller.PermissionNames);
    }

    /// <summary>An API-key caller can never manage keys, even though its creator is an admin of the workspace.</summary>
    [Fact]
    public async Task An_api_key_caller_cannot_manage_keys()
    {
        var (adminId, _, workspaceId) = await SeedWorkspaceAsync();
        var (keyId, _) = await MintAsync(adminId, workspaceId, [ActivityRead, ChangelogRead]);

        await using var ctx = AsApiKey(adminId, workspaceId, keyId);
        Assert.Equal("ApiKey.NotAllowedForApiKey", (await ctx.Sender.Send(new CreateApiKeyCommand("x", [ChangelogRead], null))).Error!.Code);
        Assert.Equal("ApiKey.NotAllowedForApiKey", (await ctx.Sender.Send(new GetApiKeysQuery())).Error!.Code);
        Assert.Equal("ApiKey.NotAllowedForApiKey", (await ctx.Sender.Send(new GetApiKeyScopesQuery())).Error!.Code);
        Assert.Equal("ApiKey.NotAllowedForApiKey", (await ctx.Sender.Send(new RevokeApiKeyCommand(keyId))).Error!.Code);
    }

    /// <summary>The "who am I" query answers a key and refuses a user session.</summary>
    [Fact]
    public async Task Current_key_query_answers_keys_only()
    {
        var (adminId, _, workspaceId) = await SeedWorkspaceAsync();
        var (keyId, _) = await MintAsync(adminId, workspaceId, [ChangelogRead]);

        await using (var asKey = AsApiKey(adminId, workspaceId, keyId))
        {
            var me = await asKey.Sender.Send(new GetCurrentApiKeyQuery());
            Assert.True(me.IsSuccess, me.Error?.Message);
            Assert.Equal(workspaceId, me.Value!.WorkspaceId);
            Assert.Equal([ChangelogRead], me.Value.Permissions.ToArray());
        }

        await using var asUser = As(adminId, workspaceId: workspaceId);
        Assert.Equal("ApiKey.NotAnApiKeyCall", (await asUser.Sender.Send(new GetCurrentApiKeyQuery())).Error!.Code);
    }

    /// <summary>A claim naming a workspace other than the key's, or a different creator, is refused: the key row decides.</summary>
    [Fact]
    public async Task A_mismatching_workspace_or_creator_claim_is_refused()
    {
        var (adminId, memberId, workspaceId) = await SeedWorkspaceAsync();
        var (otherAdmin, _, otherWorkspace) = await SeedWorkspaceAsync();
        var (keyId, _) = await MintAsync(adminId, workspaceId, [ChangelogRead]);

        await using (var wrongWorkspace = AsApiKey(adminId, otherWorkspace, keyId))
            Assert.False((await wrongWorkspace.Get<ICallerContextService>().GetAsync()).IsSuccess);
        await using (var wrongCreator = AsApiKey(memberId, workspaceId, keyId))
            Assert.False((await wrongCreator.Get<ICallerContextService>().GetAsync()).IsSuccess);
        _ = otherAdmin;
    }

    /// <summary>Every reason a key stops working is a refusal on the very next resolution: revoked, expired, creator removed, creator deactivated, workspace suspended or inactive.</summary>
    [Fact]
    public async Task A_key_dies_when_revoked_expired_or_its_creator_or_workspace_goes()
    {
        var (adminId, _, workspaceId) = await SeedWorkspaceAsync();

        async Task<ApiKeyDenial?> DenialAsync(Guid keyId)
        {
            await using var ctx = AsAnon();
            return (await ctx.Get<IApiKeyService>().ResolveAsync(keyId)).Denial;
        }

        var (revoked, _) = await MintAsync(adminId, workspaceId, [ChangelogRead]);
        var (expired, _) = await MintAsync(adminId, workspaceId, [ChangelogRead]);
        await using (var db = SeedDb())
        {
            (await db.ApiKeys.SingleAsync(k => k.Id == revoked)).RevokedAt = DateTimeOffset.UtcNow;
            (await db.ApiKeys.SingleAsync(k => k.Id == expired)).ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();
        }
        Assert.Equal(ApiKeyDenial.Revoked, await DenialAsync(revoked));
        Assert.Equal(ApiKeyDenial.Expired, await DenialAsync(expired));
        Assert.Equal(ApiKeyDenial.Unknown, await DenialAsync(Guid.NewGuid()));

        var (live, _) = await MintAsync(adminId, workspaceId, [ChangelogRead]);
        Assert.Null(await DenialAsync(live));

        await SetMembershipActiveAsync(adminId, workspaceId, false);
        Assert.Equal(ApiKeyDenial.CreatorUnavailable, await DenialAsync(live));
        await SetMembershipActiveAsync(adminId, workspaceId, true);
        Assert.Null(await DenialAsync(live));

        await using (var db = SeedDb())
        {
            (await db.Users.SingleAsync(u => u.Id == adminId)).IsActive = false;
            await db.SaveChangesAsync();
        }
        Assert.Equal(ApiKeyDenial.CreatorUnavailable, await DenialAsync(live));
        await using (var db = SeedDb())
        {
            (await db.Users.SingleAsync(u => u.Id == adminId)).IsActive = true;
            (await db.Workspaces.SingleAsync(w => w.Id == workspaceId)).IsSuspended = true;
            await db.SaveChangesAsync();
        }
        Assert.Equal(ApiKeyDenial.WorkspaceUnavailable, await DenialAsync(live));
        await using (var db = SeedDb())
        {
            (await db.Workspaces.SingleAsync(w => w.Id == workspaceId)).IsSuspended = false;
            await db.SaveChangesAsync();
        }
        Assert.Null(await DenialAsync(live));
    }

    /// <summary>A key never outlives its creator's rights: demoting the creator removes the scopes the new role lacks, and a key with none left is refused.</summary>
    [Fact]
    public async Task Demoting_the_creator_shrinks_or_kills_the_key()
    {
        var (adminId, _, workspaceId) = await SeedWorkspaceAsync();
        var (both, _) = await MintAsync(adminId, workspaceId, [ActivityRead, ChangelogRead]);
        var (activityOnly, _) = await MintAsync(adminId, workspaceId, [ActivityRead]);

        await using (var db = SeedDb())
        {
            // The standard User role holds changelog.read but not activity.read.
            (await db.WorkspaceMemberships.SingleAsync(m => m.UserId == adminId && m.WorkspaceId == workspaceId)).RoleId = UserRoleId;
            await db.SaveChangesAsync();
        }

        await using var ctx = AsAnon();
        var service = ctx.Get<IApiKeyService>();
        var shrunk = await service.ResolveAsync(both);
        Assert.Equal([ChangelogRead], shrunk.Access!.Permissions.ToArray());
        var dead = await service.ResolveAsync(activityOnly);
        Assert.Equal(ApiKeyDenial.NoPermissions, dead.Denial);
    }

    /// <summary>Switching the apiKeys feature off kills key USE too (the kill switch), and switching it back on restores it.</summary>
    [Fact]
    public async Task Feature_switch_off_stops_keys_from_authenticating()
    {
        var (adminId, _, workspaceId) = await SeedWorkspaceAsync();
        var (keyId, key) = await MintAsync(adminId, workspaceId, [ChangelogRead]);

        await SetPlatformFeatureAsync(FeatureRegistry.Keys.ApiKeys, false);
        try
        {
            await using var ctx = AsAnon();
            var result = await ctx.Get<IApiKeyService>().AuthenticateAsync(key, "127.0.0.1");
            Assert.Equal(ApiKeyDenial.FeatureDisabled, result.Denial);
        }
        finally
        {
            await ResetFeatureSwitchesAsync();
        }

        await using var again = AsAnon();
        Assert.True((await again.Get<IApiKeyService>().AuthenticateAsync(key, "127.0.0.1")).IsValid);
        _ = keyId;
    }

    /// <summary>Authentication: a malformed or unknown key is refused without a lookup leak, a valid one stamps last-used (throttled to once a minute).</summary>
    [Fact]
    public async Task Authenticate_refuses_bad_keys_and_stamps_last_used_once_a_minute()
    {
        var (adminId, _, workspaceId) = await SeedWorkspaceAsync();
        var (keyId, key) = await MintAsync(adminId, workspaceId, [ChangelogRead]);

        await using var ctx = AsAnon();
        var service = ctx.Get<IApiKeyService>();
        Assert.Equal(ApiKeyDenial.Malformed, (await service.AuthenticateAsync("nonsense", null)).Denial);
        Assert.Equal(ApiKeyDenial.Malformed, (await service.AuthenticateAsync(key[..^1], null)).Denial);
        var (unknownKey, _) = ApiKeyFormat.Generate();
        Assert.Equal(ApiKeyDenial.Unknown, (await service.AuthenticateAsync(unknownKey, null)).Denial);
        // A key with the right prefix but a wrong secret is just unknown.
        var tampered = key[..13] + new string(key[13] == 'A' ? 'B' : 'A', 1) + key[14..];
        Assert.Equal(ApiKeyDenial.Unknown, (await service.AuthenticateAsync(tampered, null)).Denial);

        Assert.True((await service.AuthenticateAsync(key, "10.1.2.3")).IsValid);
        DateTimeOffset firstStamp;
        await using (var db = SeedDb())
        {
            var row = await db.ApiKeys.AsNoTracking().SingleAsync(k => k.Id == keyId);
            Assert.NotNull(row.LastUsedAt);
            Assert.Equal("10.1.2.3", row.LastUsedIp);
            firstStamp = row.LastUsedAt!.Value;
        }

        Assert.True((await service.AuthenticateAsync(key, "10.9.9.9")).IsValid);
        await using var db2 = SeedDb();
        var again = await db2.ApiKeys.AsNoTracking().SingleAsync(k => k.Id == keyId);
        Assert.Equal(firstStamp, again.LastUsedAt);
        Assert.Equal("10.1.2.3", again.LastUsedIp);
    }

    /// <summary>The scopes query lists the allow-list and flags which the caller holds.</summary>
    [Fact]
    public async Task Scopes_query_lists_the_allow_list()
    {
        var (adminId, _, workspaceId) = await SeedWorkspaceAsync();

        await using var ctx = As(adminId, workspaceId: workspaceId);
        var scopes = (await ctx.Sender.Send(new GetApiKeyScopesQuery())).Value!;

        Assert.Equal([ActivityRead, ChangelogRead], scopes.Select(s => s.Name).OrderBy(n => n).ToArray());
        Assert.All(scopes, s => Assert.True(s.CanGrant));
    }

    /// <summary>The allow-list is read-only by construction: nothing that writes, manages users/roles or touches accounts is in it.</summary>
    [Fact]
    public void The_scope_allow_list_contains_only_read_permissions()
    {
        Assert.All(ApiKeyScopes.Allowed, p => Assert.EndsWith(".read", p.Name));
        Assert.DoesNotContain(ApiKeyScopes.Allowed, p => p.Name.StartsWith("users.") || p.Name.StartsWith("roles.") || p.Name.StartsWith("permissions."));
    }

    // ── helpers ────────────────────────────────────────────────────────────────

    private async Task<(Guid KeyId, string Key)> MintAsync(Guid adminId, Guid workspaceId, string[] scopes)
    {
        await using var ctx = As(adminId, workspaceId: workspaceId);
        var created = await ctx.Sender.Send(new CreateApiKeyCommand($"k-{Uid()}", scopes, null));
        Assert.True(created.IsSuccess, created.Error?.Message);
        return (created.Value!.ApiKey.Id, created.Value.Key);
    }

    private async Task SetMembershipActiveAsync(Guid userId, Guid workspaceId, bool active)
    {
        await using var db = SeedDb();
        (await db.WorkspaceMemberships.SingleAsync(m => m.UserId == userId && m.WorkspaceId == workspaceId)).IsActive = active;
        await db.SaveChangesAsync();
    }

    private async Task<(Guid AdminId, Guid MemberId, Guid WorkspaceId)> SeedWorkspaceAsync()
    {
        var workspaceId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var memberId = Guid.NewGuid();

        await using var db = SeedDb();
        db.Workspaces.Add(new Workspace { Id = workspaceId, Name = $"Workspace-{Uid()}" });
        db.Users.Add(new User
        {
            Id = adminId, Email = $"admin-{Uid()}@test.local", FirstName = "Admin",
            PasswordHash = "x", LastWorkspaceId = workspaceId, IsActive = true,
            Mfa = new MfaSettings { UserId = adminId }, Notifications = new NotificationSettings { UserId = adminId },
        });
        db.Users.Add(new User
        {
            Id = memberId, Email = $"member-{Uid()}@test.local", FirstName = "Member",
            PasswordHash = "x", LastWorkspaceId = workspaceId, IsActive = true,
            Mfa = new MfaSettings { UserId = memberId }, Notifications = new NotificationSettings { UserId = memberId },
        });
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = adminId, WorkspaceId = workspaceId,
            RoleId = AdminRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = memberId, WorkspaceId = workspaceId,
            RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return (adminId, memberId, workspaceId);
    }

    private async Task<Guid> SeedPlatformAdminAsync()
    {
        var id = Guid.NewGuid();
        await using var db = SeedDb();
        db.Users.Add(new User
        {
            Id = id, Email = $"sa-{Uid()}@test.local", FirstName = "Super",
            PasswordHash = "x", IsPlatformAdmin = true, IsActive = true,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        });
        await db.SaveChangesAsync();
        return id;
    }
}
