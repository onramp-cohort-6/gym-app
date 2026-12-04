using Microsoft.EntityFrameworkCore;
using SkiaSharp;
using Core.Application.Features.Auth.Queries.GetMyWorkspaces;
using Core.Application.Features.Workspaces;
using Core.Application.Features.Workspaces.Commands.DeleteWorkspaceLogo;
using Core.Application.Features.Workspaces.Commands.UpdateWorkspaceSettings;
using Core.Application.Features.Workspaces.Commands.UploadWorkspaceLogo;
using Core.Application.Features.Workspaces.Queries.GetWorkspaceSettings;
using Core.Application.Features.Workspaces.Queries.GetWorkspaces;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Plan.md Phase 11: per-workspace branding and settings (display name, logo, time zone, currency).
/// Read and written only by an admin of the caller's session workspace; every member sees the
/// branding through the workspace list.
/// </summary>
[Collection("Integration")]
public sealed class WorkspaceBrandingTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    // ── the pure rules ────────────────────────────────────────────────────────

    /// <summary>Time zones must be real IANA ids; blank means "not set".</summary>
    [Theory]
    [InlineData("Asia/Beirut", true)]
    [InlineData("UTC", true)]
    [InlineData("", true)]
    [InlineData(null, true)]
    [InlineData("Mars/Olympus", false)]
    [InlineData("not a zone", false)]
    public void Time_zone_rule(string? value, bool valid) => Assert.Equal(valid, WorkspaceSettingsRules.IsValidTimeZone(value));

    /// <summary>Currencies are exactly three letters, normalised to upper case; blank means "not set".</summary>
    [Theory]
    [InlineData("USD", true)]
    [InlineData("eur", true)]
    [InlineData("", true)]
    [InlineData("US", false)]
    [InlineData("USDX", false)]
    [InlineData("U5D", false)]
    public void Currency_rule(string? value, bool valid) => Assert.Equal(valid, WorkspaceSettingsRules.IsValidCurrency(value));

    // ── round trip ────────────────────────────────────────────────────────────

    /// <summary>An admin saves the settings and reads them back; values are trimmed, the currency upper-cased, and the change is logged.</summary>
    [Fact]
    public async Task Admin_round_trips_settings_and_the_change_is_logged()
    {
        var (adminId, _, workspaceId) = await SeedWorkspaceAsync();

        await using var ctx = As(adminId);
        var saved = await ctx.Sender.Send(new UpdateWorkspaceSettingsCommand("  Acme Gym  ", "Asia/Beirut", "usd"));
        Assert.True(saved.IsSuccess, saved.IsSuccess ? "" : saved.Error.Message);
        Assert.Equal("Acme Gym", saved.Value!.DisplayName);
        Assert.Equal("USD", saved.Value.Currency);

        var read = await ctx.Sender.Send(new GetWorkspaceSettingsQuery());
        Assert.True(read.IsSuccess);
        Assert.Equal(workspaceId, read.Value!.WorkspaceId);
        Assert.Equal("Acme Gym", read.Value.DisplayName);
        Assert.Equal("Asia/Beirut", read.Value.TimeZone);
        Assert.Equal("USD", read.Value.Currency);
        Assert.Null(read.Value.LogoUrl);

        await using var db = SeedDb();
        Assert.Equal(1, await db.ActivityLogs.CountAsync(a => a.Action == "SettingsChanged" && a.EntityId == workspaceId));
    }

    /// <summary>A blank value clears that setting, and saving identical values logs nothing new.</summary>
    [Fact]
    public async Task Blank_values_clear_settings_and_an_unchanged_save_is_not_logged()
    {
        var (adminId, _, workspaceId) = await SeedWorkspaceAsync();

        await using var ctx = As(adminId);
        await ctx.Sender.Send(new UpdateWorkspaceSettingsCommand("Acme", "UTC", "EUR"));
        await ctx.Sender.Send(new UpdateWorkspaceSettingsCommand("Acme", "UTC", "EUR"));
        var cleared = await ctx.Sender.Send(new UpdateWorkspaceSettingsCommand("   ", null, ""));
        Assert.True(cleared.IsSuccess);
        Assert.Null(cleared.Value!.DisplayName);
        Assert.Null(cleared.Value.TimeZone);
        Assert.Null(cleared.Value.Currency);

        await using var db = SeedDb();
        Assert.Equal(2, await db.ActivityLogs.CountAsync(a => a.Action == "SettingsChanged" && a.EntityId == workspaceId));
    }

    /// <summary>Invalid values are refused with field errors and nothing is stored.</summary>
    [Fact]
    public async Task Invalid_time_zone_currency_and_display_name_are_rejected()
    {
        var (adminId, _, workspaceId) = await SeedWorkspaceAsync();

        await using var ctx = As(adminId);
        var result = await ctx.Sender.Send(new UpdateWorkspaceSettingsCommand(new string('x', 201), "Mars/Olympus", "DOLLARS"));
        Assert.False(result.IsSuccess);
        Assert.Equal("Validation.Failed", result.Error.Code);
        Assert.True(result.Error.FieldErrors!.ContainsKey("DisplayName"));
        Assert.True(result.Error.FieldErrors.ContainsKey("TimeZone"));
        Assert.True(result.Error.FieldErrors.ContainsKey("Currency"));

        await using var db = SeedDb();
        var row = await db.Workspaces.SingleAsync(w => w.Id == workspaceId);
        Assert.Null(row.TimeZone);
        Assert.Null(row.Currency);
    }

    // ── scoping ───────────────────────────────────────────────────────────────

    /// <summary>A plain member of the workspace can neither read nor change its settings nor its logo.</summary>
    [Fact]
    public async Task A_plain_member_is_refused()
    {
        var (_, memberId, _) = await SeedWorkspaceAsync();

        await using var ctx = As(memberId);
        Assert.Equal("Workspace.NotAdmin", (await ctx.Sender.Send(new GetWorkspaceSettingsQuery())).Error.Code);
        Assert.Equal("Workspace.NotAdmin", (await ctx.Sender.Send(new UpdateWorkspaceSettingsCommand("X", null, null))).Error.Code);
        await using var png = PngStream();
        Assert.Equal("Workspace.NotAdmin", (await ctx.Sender.Send(new UploadWorkspaceLogoCommand(png, "image/png", png.Length))).Error.Code);
        Assert.Equal("Workspace.NotAdmin", (await ctx.Sender.Send(new DeleteWorkspaceLogoCommand())).Error.Code);
    }

    /// <summary>An admin only ever changes the workspace of their own session; another workspace is untouched.</summary>
    [Fact]
    public async Task An_admin_changes_only_their_own_workspace()
    {
        var (adminA, _, workspaceA) = await SeedWorkspaceAsync();
        var (_, _, workspaceB) = await SeedWorkspaceAsync();

        await using var ctx = As(adminA);
        Assert.True((await ctx.Sender.Send(new UpdateWorkspaceSettingsCommand("A only", "UTC", "USD"))).IsSuccess);

        await using var db = SeedDb();
        Assert.Equal("A only", (await db.Workspaces.SingleAsync(w => w.Id == workspaceA)).DisplayName);
        Assert.Null((await db.Workspaces.SingleAsync(w => w.Id == workspaceB)).DisplayName);
    }

    /// <summary>A platform admin acting in a workspace session may manage that workspace's settings.</summary>
    [Fact]
    public async Task A_platform_admin_in_the_session_workspace_may_change_it()
    {
        var (_, _, workspaceId) = await SeedWorkspaceAsync();
        var platformId = Guid.NewGuid();
        await using (var db = SeedDb())
        {
            db.Users.Add(new User
            {
                Id = platformId, Email = $"pa-{Uid()}@test.local", FirstName = "Platform",
                PasswordHash = "x", IsPlatformAdmin = true, IsActive = true, LastWorkspaceId = workspaceId,
                Mfa = new MfaSettings { UserId = platformId }, Notifications = new NotificationSettings { UserId = platformId },
            });
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = platformId, WorkspaceId = workspaceId,
                RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
        }

        await using var ctx = As(platformId);
        var result = await ctx.Sender.Send(new UpdateWorkspaceSettingsCommand("By platform", null, null));
        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Message);
    }

    // ── logo ──────────────────────────────────────────────────────────────────

    /// <summary>Uploading stores a URL on the workspace, a second upload replaces it, and delete clears it; each is logged.</summary>
    [Fact]
    public async Task Logo_upload_replace_and_delete()
    {
        var (adminId, _, workspaceId) = await SeedWorkspaceAsync();

        await using var ctx = As(adminId);
        await using var first = PngStream();
        var up1 = await ctx.Sender.Send(new UploadWorkspaceLogoCommand(first, "image/png", first.Length));
        Assert.True(up1.IsSuccess, up1.IsSuccess ? "" : up1.Error.Message);
        Assert.NotEmpty(up1.Value!);

        await using var second = PngStream();
        var up2 = await ctx.Sender.Send(new UploadWorkspaceLogoCommand(second, "image/png", second.Length));
        Assert.True(up2.IsSuccess);
        Assert.NotEqual(up1.Value, up2.Value);

        var read = await ctx.Sender.Send(new GetWorkspaceSettingsQuery());
        Assert.Equal(up2.Value, read.Value!.LogoUrl);

        Assert.True((await ctx.Sender.Send(new DeleteWorkspaceLogoCommand())).IsSuccess);
        Assert.True((await ctx.Sender.Send(new DeleteWorkspaceLogoCommand())).IsSuccess);   // idempotent

        await using var db = SeedDb();
        Assert.Null((await db.Workspaces.SingleAsync(w => w.Id == workspaceId)).LogoUrl);
        Assert.Equal(2, await db.ActivityLogs.CountAsync(a => a.Action == "LogoChanged" && a.EntityId == workspaceId));
        Assert.Equal(1, await db.ActivityLogs.CountAsync(a => a.Action == "LogoRemoved" && a.EntityId == workspaceId));
    }

    /// <summary>A file that is not a real image is refused and the existing logo stays.</summary>
    [Fact]
    public async Task An_invalid_image_is_rejected_and_keeps_the_existing_logo()
    {
        var (adminId, _, workspaceId) = await SeedWorkspaceAsync();

        await using var ctx = As(adminId);
        await using var good = PngStream();
        var up = await ctx.Sender.Send(new UploadWorkspaceLogoCommand(good, "image/png", good.Length));

        var fake = new MemoryStream(new byte[200]);
        var bad = await ctx.Sender.Send(new UploadWorkspaceLogoCommand(fake, "image/png", fake.Length));
        Assert.False(bad.IsSuccess);
        Assert.Equal("Avatar.InvalidImage", bad.Error.Code);

        await using var db = SeedDb();
        Assert.Equal(up.Value, (await db.Workspaces.SingleAsync(w => w.Id == workspaceId)).LogoUrl);
    }

    /// <summary>The upload validator refuses empty files and content types outside the allow-list.</summary>
    [Theory]
    [InlineData(0, "image/png", "FileLength")]
    [InlineData(6_000_000, "image/png", "FileLength")]
    [InlineData(10, "application/pdf", "ContentType")]
    public async Task Logo_upload_validation(long length, string contentType, string field)
    {
        var (adminId, _, _) = await SeedWorkspaceAsync();

        await using var ctx = As(adminId);
        await using var png = PngStream();
        var result = await ctx.Sender.Send(new UploadWorkspaceLogoCommand(png, contentType, length));
        Assert.Equal("Validation.Failed", result.Error.Code);
        Assert.True(result.Error.FieldErrors!.ContainsKey(field));
    }

    // ── where the branding shows ──────────────────────────────────────────────

    /// <summary>Every member sees the branding through their workspace list, and the platform console list carries it too.</summary>
    [Fact]
    public async Task Members_see_the_branding_in_the_workspace_list()
    {
        var (adminId, memberId, workspaceId) = await SeedWorkspaceAsync();
        await using (var ctx = As(adminId))
        {
            await ctx.Sender.Send(new UpdateWorkspaceSettingsCommand("Acme Gym", "Asia/Beirut", "USD"));
            await using var png = PngStream();
            await ctx.Sender.Send(new UploadWorkspaceLogoCommand(png, "image/png", png.Length));
        }

        await using var memberCtx = As(memberId);
        var mine = (await memberCtx.Sender.Send(new GetMyWorkspacesQuery())).Value!;
        var row = Assert.Single(mine, m => m.WorkspaceId == workspaceId);
        Assert.Equal("Acme Gym", row.DisplayName);
        Assert.Equal("Asia/Beirut", row.TimeZone);
        Assert.Equal("USD", row.Currency);
        Assert.NotNull(row.LogoUrl);

        var listed = (await memberCtx.Sender.Send(new GetWorkspacesQuery())).Value!.Items;
        Assert.Equal("Acme Gym", Assert.Single(listed, w => w.Id == workspaceId).DisplayName);
    }

    // ── helpers ───────────────────────────────────────────────────────────────

    private async Task<(Guid AdminId, Guid MemberId, Guid WorkspaceId)> SeedWorkspaceAsync()
    {
        var workspaceId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var memberId = Guid.NewGuid();

        await using var db = SeedDb();
        db.Workspaces.Add(new Workspace { Id = workspaceId, Name = $"Brand-{Uid()}" });
        foreach (var (id, role, name) in new[] { (adminId, AdminRoleId, "Admin"), (memberId, UserRoleId, "Member") })
        {
            db.Users.Add(new User
            {
                Id = id, Email = $"{name.ToLowerInvariant()}-{Uid()}@test.local", FirstName = name,
                PasswordHash = "x", LastWorkspaceId = workspaceId, IsActive = true,
                Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
            });
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = id, WorkspaceId = workspaceId,
                RoleId = role, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
        }
        await db.SaveChangesAsync();
        return (adminId, memberId, workspaceId);
    }

    private static MemoryStream PngStream()
    {
        using var bitmap = new SKBitmap(10, 10);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        var ms = new MemoryStream();
        data.SaveTo(ms);
        ms.Position = 0;
        return ms;
    }
}
