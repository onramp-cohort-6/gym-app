using Core.Application.Features.Changelog.Commands.AddChangelogEntry;
using Core.Application.Features.Changelog.Commands.CreateChangelogRelease;
using Core.Application.Features.Changelog.Commands.DeleteChangelogEntry;
using Core.Application.Features.Changelog.Commands.DeleteChangelogRelease;
using Core.Application.Features.Changelog.Commands.UpdateChangelogRelease;
using Core.Application.Features.Changelog.Queries.GetChangelog;
using Core.Application.Features.Changelog.Queries.GetChangelogReleaseById;
using Core.Domain.Changelog;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration tests for the Changelog vertical slice. Six demo releases (v1.3.5–v1.3.10) are
/// always present via migration seed data, so count-sensitive assertions use "at least" checks
/// or target specific newly-created versions rather than asserting an exact total — matching
/// the established pattern for other seeded catalogs (see <c>AccountIntegrationsTests</c>).
///
/// Note: like <c>AssignTicketCommand</c>/<c>TicketsManage</c>, the <c>changelog.manage</c>
/// permission is enforced only via <c>[Authorize(Policy = ...)]</c> on the controller action —
/// these tests dispatch commands directly through MediatR, bypassing that layer entirely, so
/// they deliberately do not attempt to assert permission-denial (there is nothing at the
/// handler level to test).
/// </summary>
[Collection("Integration")]
public sealed class ChangelogManagementTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    /// <summary>Seeds a user (platform admin or not) and returns a context acting as that user.</summary>
    private TestContext AsUser(bool platformAdmin)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"cl-{Uid()}@test.local", FirstName = "CL",
            PasswordHash = "x", IsPlatformAdmin = platformAdmin, IsActive = true,
            Mfa = new MfaSettings { UserId = id },
            Notifications = new NotificationSettings { UserId = id },
        };
        using (var db = SeedDb())
        {
            db.Users.Add(user);
            db.SaveChanges();
        }

        return As(id, user.Email!);
    }

    private TestContext AsPlatformAdmin() => AsUser(platformAdmin: true);

    /// <summary>
    /// The changelog is app-wide: an ordinary (non-platform) caller is refused on every write with
    /// <c>Changelog.PlatformAdminOnly</c>, even if the controller's permission claim let the request through.
    /// </summary>
    [Fact]
    public async Task Changelog_writes_are_refused_for_a_non_platform_caller()
    {
        await using var admin = AsPlatformAdmin();
        var created = await admin.Sender.Send(new CreateChangelogReleaseCommand(
            $"9.1.{Uid()}", DateTimeOffset.UtcNow, [new ChangelogEntryInput(ChangelogEntryType.Added, "seed")]));
        Assert.True(created.IsSuccess, created.Error?.Message);
        var releaseId = created.Value;

        await using var ctx = AsUser(platformAdmin: false);

        var create = await ctx.Sender.Send(new CreateChangelogReleaseCommand("9.0.1", DateTimeOffset.UtcNow, [new ChangelogEntryInput(ChangelogEntryType.Added, "x")]));
        var update = await ctx.Sender.Send(new UpdateChangelogReleaseCommand(releaseId, "9.0.2", null));
        var addEntry = await ctx.Sender.Send(new AddChangelogEntryCommand(releaseId, ChangelogEntryType.Added, "x"));
        var delEntry = await ctx.Sender.Send(new DeleteChangelogEntryCommand(releaseId, Guid.NewGuid()));
        var delRelease = await ctx.Sender.Send(new DeleteChangelogReleaseCommand(releaseId));

        Assert.Equal("Changelog.PlatformAdminOnly", create.Error!.Code);
        Assert.Equal("Changelog.PlatformAdminOnly", update.Error!.Code);
        Assert.Equal("Changelog.PlatformAdminOnly", addEntry.Error!.Code);
        Assert.Equal("Changelog.PlatformAdminOnly", delEntry.Error!.Code);
        Assert.Equal("Changelog.PlatformAdminOnly", delRelease.Error!.Code);
    }

    [Fact]
    public async Task GetChangelog_returns_seeded_releases_newest_first()
    {
        await using var ctx = AsPlatformAdmin();
        var result = await ctx.Sender.Send(new GetChangelogQuery(Page: 1, PageSize: 100));

        Assert.True(result.IsSuccess, result.Error.Message);
        Assert.True(result.Value!.TotalCount >= 6);
        var versions = result.Value.Items.Select(i => i.Version).ToList();
        Assert.Contains("1.3.10", versions);
        Assert.Contains("1.3.5", versions);

        // Newest-first ordering: v1.3.10 (2026-04-20) must appear before v1.3.5 (2025-09-29).
        Assert.True(versions.IndexOf("1.3.10") < versions.IndexOf("1.3.5"));
    }

    [Fact]
    public async Task GetChangelog_seeded_release_has_correctly_ordered_entries()
    {
        await using var ctx = AsPlatformAdmin();
        var result = await ctx.Sender.Send(new GetChangelogQuery(Page: 1, PageSize: 100));

        Assert.True(result.IsSuccess);
        var v138 = result.Value!.Items.Single(i => i.Version == "1.3.8");
        Assert.Equal(2, v138.Entries.Count);
        Assert.Equal(ChangelogEntryType.Fixed, v138.Entries[0].Type);
        Assert.Equal("Input group z-index issue", v138.Entries[0].Description);
        Assert.Equal(ChangelogEntryType.Added, v138.Entries[1].Type);
        Assert.Equal("Carousel component", v138.Entries[1].Description);
    }

    [Fact]
    public async Task GetChangelog_respects_page_size()
    {
        await using var ctx = AsPlatformAdmin();
        var result = await ctx.Sender.Send(new GetChangelogQuery(Page: 1, PageSize: 2));

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value!.Items.Count);
        Assert.True(result.Value.TotalCount >= 6);
    }

    [Fact]
    public async Task GetChangelogReleaseById_returns_entries_in_sort_order()
    {
        var release = await CreateReleaseAsync("Order test",
            (ChangelogEntryType.Fixed, "third"),
            (ChangelogEntryType.Added, "should be first"));
        // Deliberately created with "third" at SortOrder 0 — the point of this test is just
        // that GetById returns them in whatever SortOrder they were persisted with.

        await using var ctx = AsPlatformAdmin();
        var result = await ctx.Sender.Send(new GetChangelogReleaseByIdQuery(release));

        Assert.True(result.IsSuccess, result.Error.Message);
        Assert.Equal("third", result.Value!.Entries[0].Description);
        Assert.Equal("should be first", result.Value.Entries[1].Description);
    }

    [Fact]
    public async Task GetChangelogReleaseById_unknown_id_returns_not_found()
    {
        await using var ctx = AsPlatformAdmin();
        var result = await ctx.Sender.Send(new GetChangelogReleaseByIdQuery(Guid.NewGuid()));

        Assert.False(result.IsSuccess);
        Assert.Equal("Changelog.NotFound", result.Error.Code);
    }

    [Fact]
    public async Task CreateChangelogRelease_persists_release_and_entries_in_order()
    {
        var version = $"9.0.{Uid()}";
        await using var ctx = AsPlatformAdmin();
        var result = await ctx.Sender.Send(new CreateChangelogReleaseCommand(
            version,
            DateTimeOffset.UtcNow,
            [
                new ChangelogEntryInput(ChangelogEntryType.Added, "First thing"),
                new ChangelogEntryInput(ChangelogEntryType.Fixed, "Second thing")
            ]));

        Assert.True(result.IsSuccess, result.Error.Message);

        await using var getCtx = AsPlatformAdmin();
        var getResult = await getCtx.Sender.Send(new GetChangelogReleaseByIdQuery(result.Value));

        Assert.True(getResult.IsSuccess);
        Assert.Equal(version, getResult.Value!.Version);
        Assert.Equal(2, getResult.Value.Entries.Count);
        Assert.Equal("First thing", getResult.Value.Entries[0].Description);
        Assert.Equal("Second thing", getResult.Value.Entries[1].Description);
    }

    [Fact]
    public async Task CreateChangelogRelease_duplicate_version_returns_conflict()
    {
        var version = $"9.1.{Uid()}";
        await using var ctx1 = AsPlatformAdmin();
        await ctx1.Sender.Send(new CreateChangelogReleaseCommand(
            version, DateTimeOffset.UtcNow, [new ChangelogEntryInput(ChangelogEntryType.Added, "x")]));

        await using var ctx2 = AsPlatformAdmin();
        var result = await ctx2.Sender.Send(new CreateChangelogReleaseCommand(
            version, DateTimeOffset.UtcNow, [new ChangelogEntryInput(ChangelogEntryType.Added, "y")]));

        Assert.False(result.IsSuccess);
        Assert.Equal("Changelog.VersionAlreadyExists", result.Error.Code);
    }

    [Fact]
    public async Task CreateChangelogRelease_with_no_entries_is_rejected()
    {
        await using var ctx = AsPlatformAdmin();
        var result = await ctx.Sender.Send(new CreateChangelogReleaseCommand(
            $"9.2.{Uid()}", DateTimeOffset.UtcNow, []));

        Assert.False(result.IsSuccess);
        Assert.Equal("Validation.Failed", result.Error.Code);
    }

    [Fact]
    public async Task UpdateChangelogRelease_partial_update_leaves_unset_fields_unchanged()
    {
        var release = await CreateReleaseAsync("Update test", (ChangelogEntryType.Fixed, "x"));
        var newDate = new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);

        await using var updateCtx = AsPlatformAdmin();
        var update = await updateCtx.Sender.Send(new UpdateChangelogReleaseCommand(release, Version: null, ReleasedAt: newDate));
        Assert.True(update.IsSuccess, update.Error.Message);

        await using var getCtx = AsPlatformAdmin();
        var result = await getCtx.Sender.Send(new GetChangelogReleaseByIdQuery(release));

        Assert.True(result.IsSuccess);
        Assert.Equal(newDate, result.Value!.ReleasedAt);
    }

    [Fact]
    public async Task UpdateChangelogRelease_to_an_already_used_version_returns_conflict()
    {
        var takenVersion = $"9.3.{Uid()}";
        await using (var seedCtx = AsPlatformAdmin())
        {
            await seedCtx.Sender.Send(new CreateChangelogReleaseCommand(
                takenVersion, DateTimeOffset.UtcNow, [new ChangelogEntryInput(ChangelogEntryType.Added, "x")]));
        }
        var release = await CreateReleaseAsync("Conflict test", (ChangelogEntryType.Fixed, "y"));

        await using var ctx = AsPlatformAdmin();
        var result = await ctx.Sender.Send(new UpdateChangelogReleaseCommand(release, Version: takenVersion, ReleasedAt: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Changelog.VersionAlreadyExists", result.Error.Code);
    }

    [Fact]
    public async Task UpdateChangelogRelease_unknown_id_returns_not_found()
    {
        await using var ctx = AsPlatformAdmin();
        var result = await ctx.Sender.Send(new UpdateChangelogReleaseCommand(Guid.NewGuid(), Version: "9.9.9", ReleasedAt: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Changelog.NotFound", result.Error.Code);
    }

    [Fact]
    public async Task DeleteChangelogRelease_removes_release_and_its_entries()
    {
        var release = await CreateReleaseAsync("Delete test", (ChangelogEntryType.Fixed, "x"));

        await using var deleteCtx = AsPlatformAdmin();
        var delete = await deleteCtx.Sender.Send(new DeleteChangelogReleaseCommand(release));
        Assert.True(delete.IsSuccess, delete.Error.Message);

        await using var getCtx = AsPlatformAdmin();
        var result = await getCtx.Sender.Send(new GetChangelogReleaseByIdQuery(release));
        Assert.False(result.IsSuccess);
        Assert.Equal("Changelog.NotFound", result.Error.Code);
    }

    [Fact]
    public async Task DeleteChangelogRelease_unknown_id_returns_not_found()
    {
        await using var ctx = AsPlatformAdmin();
        var result = await ctx.Sender.Send(new DeleteChangelogReleaseCommand(Guid.NewGuid()));

        Assert.False(result.IsSuccess);
        Assert.Equal("Changelog.NotFound", result.Error.Code);
    }

    [Fact]
    public async Task AddChangelogEntry_appends_with_next_sort_order()
    {
        var release = await CreateReleaseAsync("Append test", (ChangelogEntryType.Fixed, "first"));

        await using var addCtx = AsPlatformAdmin();
        var add = await addCtx.Sender.Send(new AddChangelogEntryCommand(release, ChangelogEntryType.Added, "second"));
        Assert.True(add.IsSuccess, add.Error.Message);

        await using var getCtx = AsPlatformAdmin();
        var result = await getCtx.Sender.Send(new GetChangelogReleaseByIdQuery(release));

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value!.Entries.Count);
        Assert.Equal("first", result.Value.Entries[0].Description);
        Assert.Equal("second", result.Value.Entries[1].Description);
    }

    [Fact]
    public async Task AddChangelogEntry_unknown_release_returns_not_found()
    {
        await using var ctx = AsPlatformAdmin();
        var result = await ctx.Sender.Send(new AddChangelogEntryCommand(Guid.NewGuid(), ChangelogEntryType.Fixed, "x"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Changelog.NotFound", result.Error.Code);
    }

    [Fact]
    public async Task DeleteChangelogEntry_removes_only_that_entry()
    {
        var release = await CreateReleaseAsync("Entry delete test",
            (ChangelogEntryType.Fixed, "keep"),
            (ChangelogEntryType.Added, "remove"));

        await using var getBeforeCtx = AsPlatformAdmin();
        var before = await getBeforeCtx.Sender.Send(new GetChangelogReleaseByIdQuery(release));
        var entryToRemove = before.Value!.Entries.Single(e => e.Description == "remove");

        await using var deleteCtx = AsPlatformAdmin();
        var delete = await deleteCtx.Sender.Send(new DeleteChangelogEntryCommand(release, entryToRemove.Id));
        Assert.True(delete.IsSuccess, delete.Error.Message);

        await using var getAfterCtx = AsPlatformAdmin();
        var after = await getAfterCtx.Sender.Send(new GetChangelogReleaseByIdQuery(release));
        var entry = Assert.Single(after.Value!.Entries);
        Assert.Equal("keep", entry.Description);
    }

    /// <summary>An entry id that belongs to a *different* release must not be deletable via
    /// another release's route — scoped exactly like <c>PhoneNumber</c>'s cross-user check.</summary>
    [Fact]
    public async Task DeleteChangelogEntry_belonging_to_another_release_returns_not_found()
    {
        var releaseA = await CreateReleaseAsync("Release A", (ChangelogEntryType.Fixed, "a-entry"));
        var releaseB = await CreateReleaseAsync("Release B", (ChangelogEntryType.Fixed, "b-entry"));

        await using var getCtx = AsPlatformAdmin();
        var releaseAData = await getCtx.Sender.Send(new GetChangelogReleaseByIdQuery(releaseA));
        var entryIdFromA = releaseAData.Value!.Entries[0].Id;

        await using var deleteCtx = AsPlatformAdmin();
        var result = await deleteCtx.Sender.Send(new DeleteChangelogEntryCommand(releaseB, entryIdFromA));

        Assert.False(result.IsSuccess);
        Assert.Equal("Changelog.EntryNotFound", result.Error.Code);
    }

    [Fact]
    public async Task DeleteChangelogEntry_unknown_entry_returns_not_found()
    {
        var release = await CreateReleaseAsync("Unknown entry test", (ChangelogEntryType.Fixed, "x"));

        await using var ctx = AsPlatformAdmin();
        var result = await ctx.Sender.Send(new DeleteChangelogEntryCommand(release, Guid.NewGuid()));

        Assert.False(result.IsSuccess);
        Assert.Equal("Changelog.EntryNotFound", result.Error.Code);
    }

    /// <summary>Creates a release with the given entries (in order) via the real command
    /// pipeline and returns its id, for tests that need an existing release to act on.</summary>
    private async Task<Guid> CreateReleaseAsync(string label, params (ChangelogEntryType Type, string Description)[] entries)
    {
        await using var ctx = AsPlatformAdmin();
        var result = await ctx.Sender.Send(new CreateChangelogReleaseCommand(
            $"0.0.{Uid()}",
            DateTimeOffset.UtcNow,
            entries.Select(e => new ChangelogEntryInput(e.Type, e.Description)).ToList()));

        Assert.True(result.IsSuccess, $"[{label}] {result.Error?.Message}");
        return result.Value;
    }
}
