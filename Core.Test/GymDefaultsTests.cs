using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Application.Features.Workspaces.Commands.CreateWorkspace;
using Core.Domain.Ai;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Infrastructure.Persistence;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>The time zone, settings, point rules and knowledge outlines a new gym starts with.</summary>
[Collection("Integration")]
public sealed class GymDefaultsTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly (string Code, int Points, bool IsEnabled)[] ExpectedRules =
    [
        ("BuddyDay", 35, false),
        ("ChallengeTop3", 250, true),
        ("CheckIn", 50, true),
        ("Comeback14", 50, true),
        ("Streak3", 0, true),
        ("Streak4", 40, true),
        ("Streak5", 75, true),
        ("Visit6", 100, false),
        ("Visit7", 125, false),
    ];

    /// <summary>A gym created by a platform admin has the time zone, one settings row and exactly the nine rules.</summary>
    [Fact]
    public async Task Managed_gym_gets_time_zone_settings_and_point_rules()
    {
        var adminId = await SeedUserAsync(isPlatformAdmin: true);

        var gymId = await CreateWorkspaceAsync(adminId);

        await using var db = SeedDb();
        var workspace = await db.Workspaces.SingleAsync(w => w.Id == gymId);
        Assert.Equal(WorkspaceKind.Managed, workspace.Kind);
        Assert.Equal("Asia/Beirut", workspace.TimeZone);

        await using var gymDb = GymDb(gymId);
        var settings = await gymDb.GymSettings.SingleAsync();
        Assert.Equal(gymId, settings.WorkspaceId);
        Assert.Equal(8, settings.JoinCode.Length);
        Assert.True(settings.JoinCodeActive);
        Assert.NotEmpty(settings.CheckInQrToken);
        Assert.True(settings.JoinRequiresApproval);
        Assert.Equal(GymSettings.DefaultDailyPointCap, settings.DailyPointCap);

        var rules = await gymDb.PointRules.ToListAsync();
        Assert.Equal(ExpectedRules, rules.Select(r => (r.Code, r.Points, r.IsEnabled)).OrderBy(r => r.Code, StringComparer.Ordinal));
    }

    /// <summary>Two gyms get their own settings and rules, and a context scoped to one reads nothing of the other.</summary>
    [Fact]
    public async Task Two_gyms_get_their_own_rows_and_do_not_see_each_other()
    {
        var adminId = await SeedUserAsync(isPlatformAdmin: true);

        var first = await CreateWorkspaceAsync(adminId);
        var second = await CreateWorkspaceAsync(adminId);

        var codes = new List<string>();
        foreach (var gymId in new[] { first, second })
        {
            await using var gymDb = GymDb(gymId);
            var settings = await gymDb.GymSettings.SingleAsync();
            var rules = await gymDb.PointRules.ToListAsync();

            Assert.Equal(gymId, settings.WorkspaceId);
            Assert.Equal(ExpectedRules.Length, rules.Count);
            Assert.All(rules, r => Assert.Equal(gymId, r.WorkspaceId));
            codes.Add(settings.JoinCode);
        }

        Assert.NotEqual(codes[0], codes[1]);
    }

    /// <summary>A self-service (Personal) workspace gets no time zone, settings or point rules.</summary>
    [Fact]
    public async Task Personal_workspace_gets_no_gym_defaults()
    {
        var userId = await SeedUserAsync(isPlatformAdmin: false);

        var workspaceId = await CreateWorkspaceAsync(userId);

        await using var db = SeedDb();
        var workspace = await db.Workspaces.SingleAsync(w => w.Id == workspaceId);
        Assert.Equal(WorkspaceKind.Personal, workspace.Kind);
        Assert.Null(workspace.TimeZone);

        await using var gymDb = GymDb(workspaceId);
        Assert.Empty(await gymDb.GymSettings.ToListAsync());
        Assert.Empty(await gymDb.PointRules.ToListAsync());
        Assert.Empty(await gymDb.KnowledgeDocuments.ToListAsync());
    }

    /// <summary>A new gym has three draft English outlines, not indexed, with no chunks, created by the caller.</summary>
    [Fact]
    public async Task Managed_gym_gets_three_draft_knowledge_outlines()
    {
        var adminId = await SeedUserAsync(isPlatformAdmin: true);

        var gymId = await CreateWorkspaceAsync(adminId);

        await using var gymDb = GymDb(gymId);
        var documents = await gymDb.KnowledgeDocuments.ToListAsync();
        Assert.Equal(
            [("FAQ", KnowledgeSource.Faq), ("Gym rules", KnowledgeSource.Policy), ("Opening hours", KnowledgeSource.Policy)],
            documents.Select(d => (d.Title, d.SourceType)).OrderBy(d => d.Title, StringComparer.Ordinal));
        Assert.All(documents, d =>
        {
            Assert.Equal(gymId, d.WorkspaceId);
            Assert.Equal("en", d.Language);
            Assert.Equal(KnowledgeStatus.Draft, d.Status);
            Assert.Null(d.IndexedAt);
            Assert.Null(d.ContentHash);
            Assert.Null(d.MediaAssetId);
            Assert.Equal(adminId, d.CreatedByUserId);
        });
        Assert.Empty(await gymDb.KnowledgeChunks.ToListAsync());
    }

    /// <summary>Every outline has blanks to fill in and no digits, so it states no hours, prices or limits.</summary>
    [Fact]
    public void Knowledge_outlines_have_blanks_and_no_figures()
    {
        Assert.All(GymDefaults.KnowledgeTemplates, t =>
        {
            Assert.Matches(@"\[[^\]]+\]", t.Content);
            Assert.DoesNotMatch(@"\d", t.Content);
        });
    }

    /// <summary>A context scoped to one gym reads only its own outlines, not the other gym's.</summary>
    [Fact]
    public async Task A_gym_cannot_read_another_gyms_knowledge_documents()
    {
        var adminId = await SeedUserAsync(isPlatformAdmin: true);

        var first = await CreateWorkspaceAsync(adminId);
        var second = await CreateWorkspaceAsync(adminId);

        await using var firstDb = GymDb(first);
        await using var secondDb = GymDb(second);
        var firstDocuments = await firstDb.KnowledgeDocuments.ToListAsync();
        var secondIds = await secondDb.KnowledgeDocuments.Select(d => d.Id).ToListAsync();

        Assert.Equal(GymDefaults.KnowledgeTemplates.Count, firstDocuments.Count);
        Assert.Equal(GymDefaults.KnowledgeTemplates.Count, secondIds.Count);
        Assert.All(firstDocuments, d => Assert.Equal(first, d.WorkspaceId));
        Assert.False(await firstDb.KnowledgeDocuments.AnyAsync(d => secondIds.Contains(d.Id)));
    }

    private async Task<Guid> CreateWorkspaceAsync(Guid userId)
    {
        await using var ctx = As(userId);
        var result = await ctx.Sender.Send(new CreateWorkspaceCommand($"gym-{Uid()}"));
        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");
        return result.Value!.WorkspaceId;
    }

    /// <summary>A context under the tenancy filter of one gym.</summary>
    private CoreDbContext GymDb(Guid gymId)
    {
        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        scope.UseWorkspace(gymId);
        return new CoreDbContext(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope);
    }

    private async Task<Guid> SeedUserAsync(bool isPlatformAdmin)
    {
        var id = Guid.NewGuid();
        await using var db = SeedDb();
        db.Users.Add(new User
        {
            Id = id,
            Email = $"gym-defaults-{Uid()}@test.local",
            PasswordHash = "x",
            IsActive = true,
            IsPlatformAdmin = isPlatformAdmin,
            Mfa = new MfaSettings { UserId = id },
            Notifications = new NotificationSettings { UserId = id },
        });
        await db.SaveChangesAsync();
        return id;
    }
}
