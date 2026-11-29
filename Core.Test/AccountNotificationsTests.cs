using System.Text.Json;
using Core.Application.Features.Account.Commands.UpdateMyNotifications;
using Core.Application.Features.Account.Queries.GetMyNotifications;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration tests for the Account "notification preferences" feature
/// (<c>GetMyNotificationsQuery</c> / <c>UpdateMyNotificationsCommand</c>).
///
/// Not to be confused with <c>NotificationTests.cs</c>, which covers the separate
/// notification INBOX feature.
/// </summary>
[Collection("Integration")]
public sealed class AccountNotificationsTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    /// <summary>A fresh user with no stored preferences should get the handler's hardcoded defaults.</summary>
    [Fact]
    public async Task GetMyNotifications_returns_defaults_for_fresh_user()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new GetMyNotificationsQuery());

        Assert.True(result.IsSuccess);
        Assert.True(result.Value!.Desktop);
        Assert.True(result.Value.UnreadMessageBadge);
        Assert.Contains("newsAndUpdate", result.Value.Email);
        Assert.Equal("allActivity", result.Value.NotifyMeAbout);
    }

    /// <summary>Values written by an update must be visible on a subsequent read.</summary>
    [Fact]
    public async Task UpdateMyNotifications_then_get_reflects_new_values()
    {
        var user = await SeedUserAsync();

        await using var updateCtx = As(user.Id, user.Email);
        var update = await updateCtx.Sender.Send(new UpdateMyNotificationsCommand(
            Desktop: false,
            UnreadMessageBadge: false,
            Email: ["productUpdate"],
            NotifyMeAbout: "directMessages"));

        Assert.True(update.IsSuccess, update.Error.Message);

        await using var getCtx = As(user.Id, user.Email);
        var prefs = await getCtx.Sender.Send(new GetMyNotificationsQuery());

        Assert.True(prefs.IsSuccess);
        Assert.False(prefs.Value!.Desktop);
        Assert.False(prefs.Value.UnreadMessageBadge);
        Assert.Contains("productUpdate", prefs.Value.Email);
        Assert.Equal("directMessages", prefs.Value.NotifyMeAbout);
    }

    /// <summary>The query path rejects anonymous callers with Auth.Unauthorized.</summary>
    [Fact]
    public async Task GetMyNotifications_anonymous_returns_unauthorized()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new GetMyNotificationsQuery());
        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    /// <summary>The command path also rejects anonymous callers with Auth.Unauthorized.</summary>
    [Fact]
    public async Task UpdateMyNotifications_anonymous_returns_unauthorized()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new UpdateMyNotificationsCommand(
            Desktop: false,
            UnreadMessageBadge: false,
            Email: ["productUpdate"],
            NotifyMeAbout: "directMessages"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    /// <summary>
    /// Persisting a maximal payload (multi-value Email array plus every other field) must
    /// round-trip every field. Verified by reading the NotificationSettings row directly via
    /// SeedDb(), independently of the query handler.
    /// </summary>
    [Fact]
    public async Task UpdateMyNotifications_persists_all_fields_maximal()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var update = await ctx.Sender.Send(new UpdateMyNotificationsCommand(
            Desktop: false,
            UnreadMessageBadge: true,
            Email: ["newsAndUpdate", "productUpdate", "tipsAndTutorial"],
            NotifyMeAbout: "mentionsOnly"));

        Assert.True(update.IsSuccess, update.Error.Message);

        await using var db = SeedDb();
        var settings = await db.NotificationSettings
            .Where(n => n.UserId == user.Id)
            .SingleAsync();

        Assert.False(settings.Desktop);
        Assert.True(settings.UnreadMessageBadge);
        var emails = JsonSerializer.Deserialize<List<string>>(settings.Email);
        Assert.Equal(["newsAndUpdate", "productUpdate", "tipsAndTutorial"], emails);
        Assert.Equal("mentionsOnly", settings.NotifyMeAbout);
    }

    /// <summary>Sending the same update command twice is idempotent — both succeed and the final state is unchanged.</summary>
    [Fact]
    public async Task UpdateMyNotifications_is_idempotent_when_sent_twice()
    {
        var user = await SeedUserAsync();
        var command = new UpdateMyNotificationsCommand(
            Desktop: false,
            UnreadMessageBadge: false,
            Email: ["productUpdate"],
            NotifyMeAbout: "directMessages");

        await using (var firstCtx = As(user.Id, user.Email))
        {
            var first = await firstCtx.Sender.Send(command);
            Assert.True(first.IsSuccess, first.Error.Message);
        }

        await using (var secondCtx = As(user.Id, user.Email))
        {
            var second = await secondCtx.Sender.Send(command);
            Assert.True(second.IsSuccess, second.Error.Message);
        }

        await using var getCtx = As(user.Id, user.Email);
        var prefs = await getCtx.Sender.Send(new GetMyNotificationsQuery());

        Assert.True(prefs.IsSuccess);
        Assert.False(prefs.Value!.Desktop);
        Assert.False(prefs.Value.UnreadMessageBadge);
        Assert.Single(prefs.Value.Email);
        Assert.Contains("productUpdate", prefs.Value.Email);
        Assert.Equal("directMessages", prefs.Value.NotifyMeAbout);
    }

    /// <summary>
    /// An Email column holding valid JSON that isn't a string array must be caught by the
    /// handler's `catch (JsonException)` branch and fall back to the hardcoded default email
    /// list — the other three fields are real typed columns now, so only Email can carry a
    /// deserialisation failure. (The column is jsonb, so truly unparseable text can never be
    /// stored; valid JSON of the wrong shape is the only failure mode that can exist.)
    /// </summary>
    [Fact]
    public async Task GetMyNotifications_returns_default_when_email_json_is_wrong_shape()
    {
        var user = await SeedUserAsync();

        await using (var db = SeedDb())
        {
            var tracked = await db.NotificationSettings.SingleAsync(n => n.UserId == user.Id);
            tracked.Email = """{"unexpected":"shape"}""";
            await db.SaveChangesAsync();
        }

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new GetMyNotificationsQuery());

        Assert.True(result.IsSuccess);
        Assert.True(result.Value!.Desktop);
        Assert.True(result.Value.UnreadMessageBadge);
        Assert.Contains("newsAndUpdate", result.Value.Email);
        Assert.Equal("allActivity", result.Value.NotifyMeAbout);
    }

    /// <summary>
    /// The literal string "null" deserializes successfully (no JsonException) but yields a null
    /// DTO — this exercises the handler's separate `prefs is null` fallback branch, distinct
    /// from the wrong-shape-JSON catch branch.
    /// </summary>
    [Fact]
    public async Task GetMyNotifications_returns_default_when_preferences_json_is_literal_null()
    {
        var user = await SeedUserAsync();

        await using (var db = SeedDb())
        {
            var tracked = await db.NotificationSettings.SingleAsync(n => n.UserId == user.Id);
            tracked.Email = "null";
            await db.SaveChangesAsync();
        }

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new GetMyNotificationsQuery());

        Assert.True(result.IsSuccess);
        Assert.True(result.Value!.Desktop);
        Assert.True(result.Value.UnreadMessageBadge);
        Assert.Contains("newsAndUpdate", result.Value.Email);
        Assert.Equal("allActivity", result.Value.NotifyMeAbout);
    }

    /// <summary>
    /// An explicit empty Email array must be persisted and read back as-is, not coerced into the
    /// default email list — the handler distinguishes null from [] via `??`, which only
    /// substitutes on null, not on an empty collection.
    /// </summary>
    [Fact]
    public async Task UpdateMyNotifications_with_empty_email_list_persists_empty_not_default()
    {
        var user = await SeedUserAsync();

        await using var updateCtx = As(user.Id, user.Email);
        var update = await updateCtx.Sender.Send(new UpdateMyNotificationsCommand(
            Desktop: true,
            UnreadMessageBadge: true,
            Email: [],
            NotifyMeAbout: "allActivity"));

        Assert.True(update.IsSuccess, update.Error.Message);

        await using var getCtx = As(user.Id, user.Email);
        var prefs = await getCtx.Sender.Send(new GetMyNotificationsQuery());

        Assert.True(prefs.IsSuccess);
        Assert.Empty(prefs.Value!.Email);
    }

    /// <summary>
    /// There is no FluentValidation validator registered for UpdateMyNotificationsCommand
    /// (only Command.cs and CommandHandler.cs exist in its feature folder), so arbitrary
    /// NotifyMeAbout values are currently accepted and persisted verbatim. This documents
    /// current behavior — it is not asserting that this is desired validation.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("totallyUnknownValue")]
    public async Task UpdateMyNotifications_accepts_unrestricted_notifyMeAbout_value(string notifyMeAbout)
    {
        var user = await SeedUserAsync();

        await using var updateCtx = As(user.Id, user.Email);
        var update = await updateCtx.Sender.Send(new UpdateMyNotificationsCommand(
            Desktop: true,
            UnreadMessageBadge: true,
            Email: ["newsAndUpdate"],
            NotifyMeAbout: notifyMeAbout));

        Assert.True(update.IsSuccess, update.Error.Message);

        await using var getCtx = As(user.Id, user.Email);
        var prefs = await getCtx.Sender.Send(new GetMyNotificationsQuery());

        Assert.True(prefs.IsSuccess);
        Assert.Equal(notifyMeAbout, prefs.Value!.NotifyMeAbout);
    }

    /// <summary>Seeds a fresh, active user directly via the raw DbContext (bypassing the API/handlers).</summary>
    private async Task<User> SeedUserAsync()
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"notif-{Uid()}@test.local",
            PasswordHash = "x",
            IsActive = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }
}
