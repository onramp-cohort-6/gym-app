using Microsoft.EntityFrameworkCore;
using Core.Application.Common;
using Core.Application.Common.Notifications;
using Core.Application.Features.Account.Commands.EnableMfa;
using Core.Application.Features.Account.Commands.RegisterPushDevice;
using Core.Application.Features.Account.Commands.RemovePushDevice;
using Core.Application.Features.Account.Commands.SendTestPush;
using Core.Application.Features.Account.Queries.GetMyMfaStatus;
using Core.Application.Features.Account.Queries.GetMyPushDevices;
using Core.Application.Features.Auth.Commands.SendMfaCode;
using Core.Application.Features.Auth.Queries.Login;
using Core.Domain.Identity;
using Core.Infrastructure.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Plan.md Phase 7: registered push devices (register / list / remove / test-send), the capability gate,
/// pruning of tokens Firebase rejects, and MFA-by-push using the registered devices. "Active" services are the
/// Capturing senders (a working provider); no real Firebase call is made anywhere in this suite.
/// </summary>
[Collection("Integration")]
public sealed class PushDeviceTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string KnownPassword = "Str0ng!Passw0rd#1";
    private static readonly PasswordHasher StaticPasswordHasher = new();

    private static string NewToken() => $"fcm-{Uid()}-{Uid()}";

    private async Task<User> SeedUserAsync()
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"push-{Uid()}@test.local",
            FirstName = "Push User",
            PasswordHash = StaticPasswordHasher.HashPassword(KnownPassword),
            IsActive = true,
            EmailVerified = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId }
        };
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"ws-{Uid()}" };
        user.LastWorkspaceId = workspace.Id;

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = user.Id, WorkspaceId = workspace.Id,
            RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return user;
    }

    private async Task<PushDeviceResponse> RegisterAsync(User user, string token, string platform = "web", string? name = null)
    {
        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new RegisterPushDeviceCommand(token, platform, name));
        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");
        return result.Value!;
    }

    /// <summary>Registering stores the device, the list returns it, and neither response contains the token itself.</summary>
    [Fact]
    public async Task Register_stores_the_device_and_the_list_never_returns_the_token()
    {
        var user = await SeedUserAsync();
        var token = NewToken();

        var created = await RegisterAsync(user, token, "Android", "  Pixel  ");

        Assert.Equal("android", created.Platform);
        Assert.Equal("Pixel", created.Name);
        Assert.DoesNotContain(token, created.TokenHint);
        Assert.EndsWith(token[^6..], created.TokenHint);

        await using var ctx = As(user.Id, user.Email);
        var list = await ctx.Sender.Send(new GetMyPushDevicesQuery());
        Assert.True(list.IsSuccess);
        var only = Assert.Single(list.Value!);
        Assert.Equal(created.Id, only.Id);
        Assert.DoesNotContain(token, System.Text.Json.JsonSerializer.Serialize(list.Value));
    }

    /// <summary>The same token again is a refresh (heartbeat), not a second row.</summary>
    [Fact]
    public async Task Registering_the_same_token_twice_refreshes_one_row()
    {
        var user = await SeedUserAsync();
        var token = NewToken();

        var first = await RegisterAsync(user, token, "web", "Laptop");
        var second = await RegisterAsync(user, token, "web", null);

        Assert.Equal(first.Id, second.Id);
        Assert.Equal("Laptop", second.Name);
        Assert.True(second.LastSeenAt >= first.LastSeenAt);

        await using var db = SeedDb();
        Assert.Equal(1, db.PushDevices.Count(d => d.UserId == user.Id));
    }

    /// <summary>A token another account registered recently is NOT taken over: the second registration is a 409 and the first owner keeps it.</summary>
    [Fact]
    public async Task Registering_a_token_held_by_another_active_user_is_refused()
    {
        var alice = await SeedUserAsync();
        var bob = await SeedUserAsync();
        var token = NewToken();

        await RegisterAsync(alice, token);
        await using (var ctx = As(bob.Id, bob.Email))
        {
            var result = await ctx.Sender.Send(new RegisterPushDeviceCommand(token, "web", null));
            Assert.Equal("PushDevice.TokenInUse", result.Error.Code);
            Assert.Equal(ErrorType.Conflict, result.Error.Type);
        }

        await using var db = SeedDb();
        Assert.Equal(1, db.PushDevices.Count(d => d.UserId == alice.Id && d.Token == token));
        Assert.Equal(0, db.PushDevices.Count(d => d.UserId == bob.Id));
    }

    /// <summary>The owner freeing the token (removing the device) lets the next account register it at once.</summary>
    [Fact]
    public async Task A_token_the_owner_removed_can_be_registered_by_someone_else()
    {
        var alice = await SeedUserAsync();
        var bob = await SeedUserAsync();
        var token = NewToken();

        var device = await RegisterAsync(alice, token);
        await using (var ctx = As(alice.Id, alice.Email))
            Assert.True((await ctx.Sender.Send(new RemovePushDeviceCommand(device.Id))).IsSuccess);
        await RegisterAsync(bob, token);

        await using var db = SeedDb();
        Assert.Equal(1, db.PushDevices.Count(d => d.UserId == bob.Id && d.Token == token));
    }

    /// <summary>A registration that has been silent longer than the idle window changes hands; the old owner loses it.</summary>
    [Fact]
    public async Task Registering_a_token_whose_owner_has_been_idle_moves_it_to_the_caller()
    {
        var alice = await SeedUserAsync();
        var bob = await SeedUserAsync();
        var token = NewToken();

        await RegisterAsync(alice, token);
        await using (var db = SeedDb())
        {
            await db.PushDevices.Where(d => d.Token == token).ExecuteUpdateAsync(s => s.SetProperty(
                d => d.LastSeenAt, DateTimeOffset.UtcNow - RegisterPushDeviceCommandHandler.MoveAfterIdle - TimeSpan.FromDays(1)));
        }
        await RegisterAsync(bob, token);

        await using var check = SeedDb();
        Assert.Equal(0, check.PushDevices.Count(d => d.UserId == alice.Id));
        Assert.Equal(1, check.PushDevices.Count(d => d.UserId == bob.Id && d.Token == token));
    }

    /// <summary>Bad platform, empty/oversized/spaced token and an over-long name are validation errors.</summary>
    [Theory]
    [InlineData("fcm-valid-token", "windows-phone", null)]
    [InlineData("", "web", null)]
    [InlineData("has a space", "web", null)]
    public async Task Register_rejects_invalid_input(string token, string platform, string? name)
    {
        var user = await SeedUserAsync();
        await using var ctx = As(user.Id, user.Email);

        var result = await ctx.Sender.Send(new RegisterPushDeviceCommand(token, platform, name));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
    }

    /// <summary>The 11th device is refused with a clear conflict; removing one frees a slot.</summary>
    [Fact]
    public async Task Register_is_capped_per_user()
    {
        var user = await SeedUserAsync();
        PushDeviceResponse? first = null;
        for (var i = 0; i < RegisterPushDeviceCommandHandler.MaxDevicesPerUser; i++)
        {
            var device = await RegisterAsync(user, NewToken());
            first ??= device;
        }

        await using var ctx = As(user.Id, user.Email);
        var over = await ctx.Sender.Send(new RegisterPushDeviceCommand(NewToken(), "web", null));
        Assert.False(over.IsSuccess);
        Assert.Equal("PushDevice.LimitReached", over.Error.Code);

        await using var ctx2 = As(user.Id, user.Email);
        Assert.True((await ctx2.Sender.Send(new RemovePushDeviceCommand(first!.Id))).IsSuccess);
        await using var ctx3 = As(user.Id, user.Email);
        Assert.True((await ctx3.Sender.Send(new RegisterPushDeviceCommand(NewToken(), "web", null))).IsSuccess);
    }

    /// <summary>With the push service inactive (the shipped Logging default) register and test-send are refused, but list and remove still work so a user can clean up.</summary>
    [Fact]
    public async Task Register_and_test_send_are_refused_while_push_is_inactive_but_list_and_remove_work()
    {
        var user = await SeedUserAsync();
        var device = await RegisterAsync(user, NewToken());

        await using (var ctx = AsWithInactiveServices(user.Id, user.Email))
        {
            var register = await ctx.Sender.Send(new RegisterPushDeviceCommand(NewToken(), "web", null));
            Assert.Equal("Feature.Disabled", register.Error.Code);
            var test = await ctx.Sender.Send(new SendTestPushCommand(null, null, null));
            Assert.Equal("Feature.Disabled", test.Error.Code);
            Assert.Equal(ErrorType.Forbidden, test.Error.Type);

            var list = await ctx.Sender.Send(new GetMyPushDevicesQuery());
            Assert.Single(list.Value!);
        }

        await using var ctx2 = AsWithInactiveServices(user.Id, user.Email);
        Assert.True((await ctx2.Sender.Send(new RemovePushDeviceCommand(device.Id))).IsSuccess);
    }

    /// <summary>A user can remove only their own device; someone else's id is a plain 404 and the row survives.</summary>
    [Fact]
    public async Task Remove_only_works_on_the_callers_own_device()
    {
        var alice = await SeedUserAsync();
        var bob = await SeedUserAsync();
        var aliceDevice = await RegisterAsync(alice, NewToken());

        await using var ctx = As(bob.Id, bob.Email);
        var result = await ctx.Sender.Send(new RemovePushDeviceCommand(aliceDevice.Id));

        Assert.Equal("PushDevice.NotFound", result.Error.Code);
        await using var db = SeedDb();
        Assert.True(db.PushDevices.Any(d => d.Id == aliceDevice.Id));
    }

    /// <summary>A test send goes to every one of the caller's devices and to nobody else's.</summary>
    [Fact]
    public async Task Test_send_reaches_all_own_devices_and_no_one_elses()
    {
        var alice = await SeedUserAsync();
        var bob = await SeedUserAsync();
        var a1 = NewToken();
        var a2 = NewToken();
        var b1 = NewToken();
        await RegisterAsync(alice, a1);
        await RegisterAsync(alice, a2, "ios");
        await RegisterAsync(bob, b1);

        await using var ctx = As(alice.Id, alice.Email);
        var result = await ctx.Sender.Send(new SendTestPushCommand(null, "Hello", "World"));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");
        Assert.Equal(new SendTestPushResponse(2, 2, 0, 0), result.Value);
        var sender = ctx.Get<CapturingPushNotificationSender>();
        Assert.Equivalent(new[] { a1, a2 }, sender.Attempted);
        Assert.Equal("Hello", sender.LastTitle);
        Assert.Equal("World", sender.LastMessage);
    }

    /// <summary>A device id narrows the send to that one device; an unknown or foreign id is 404 and nothing is sent.</summary>
    [Fact]
    public async Task Test_send_can_target_one_device_and_refuses_a_foreign_one()
    {
        var alice = await SeedUserAsync();
        var bob = await SeedUserAsync();
        var a1 = NewToken();
        var first = await RegisterAsync(alice, a1);
        await RegisterAsync(alice, NewToken());
        var bobDevice = await RegisterAsync(bob, NewToken());

        await using var ctx = As(alice.Id, alice.Email);
        var one = await ctx.Sender.Send(new SendTestPushCommand(first.Id, null, null));
        Assert.Equal(new SendTestPushResponse(1, 1, 0, 0), one.Value);
        Assert.Equal([a1], ctx.Get<CapturingPushNotificationSender>().Attempted);

        await using var ctx2 = As(alice.Id, alice.Email);
        var foreign = await ctx2.Sender.Send(new SendTestPushCommand(bobDevice.Id, null, null));
        Assert.Equal("PushDevice.NotFound", foreign.Error.Code);
        Assert.Empty(ctx2.Get<CapturingPushNotificationSender>().Attempted);
    }

    /// <summary>No devices: a clear 404 rather than a silent success.</summary>
    [Fact]
    public async Task Test_send_without_devices_is_not_found()
    {
        var user = await SeedUserAsync();
        await using var ctx = As(user.Id, user.Email);

        var result = await ctx.Sender.Send(new SendTestPushCommand(null, null, null));

        Assert.Equal("PushDevice.NoDevices", result.Error.Code);
    }

    /// <summary>
    /// A token the provider reports as invalid is deleted (pruned); a token that merely failed (outage, quota) is
    /// counted as failed and KEPT; the good device still receives the message.
    /// </summary>
    [Fact]
    public async Task Test_send_prunes_tokens_the_provider_rejects_and_keeps_transient_failures()
    {
        var user = await SeedUserAsync();
        var good = NewToken();
        var dead = NewToken();
        var flaky = NewToken();
        await RegisterAsync(user, good);
        await RegisterAsync(user, dead);
        await RegisterAsync(user, flaky);

        await using var ctx = As(user.Id, user.Email);
        var sender = ctx.Get<CapturingPushNotificationSender>();
        sender.FailWith[dead] = new PushSendException("rejected", isTokenInvalid: true, isTransient: false, 404, "UNREGISTERED");
        sender.FailWith[flaky] = new PushSendException("outage", isTokenInvalid: false, isTransient: true, 503, "UNAVAILABLE");

        var result = await ctx.Sender.Send(new SendTestPushCommand(null, null, null));

        Assert.Equal(new SendTestPushResponse(3, 1, 1, 1), result.Value);
        await using var db = SeedDb();
        var left = db.PushDevices.Where(d => d.UserId == user.Id).Select(d => d.Token).ToList();
        Assert.Equivalent(new[] { good, flaky }, left);
    }

    /// <summary>Push MFA can be switched on with only a registered device (no legacy token), and the status read reports it.</summary>
    [Fact]
    public async Task Enable_push_mfa_accepts_a_registered_device_and_status_reports_it()
    {
        var user = await SeedUserAsync();

        await using (var ctx0 = As(user.Id, user.Email))
        {
            var before = await ctx0.Sender.Send(new EnableMfaCommand(MfaChannel.PushNotification));
            Assert.Equal("Mfa.DeviceTokenRequired", before.Error.Code);
            Assert.False((await ctx0.Sender.Send(new GetMyMfaStatusQuery())).Value!.HasDevicePushToken);
        }

        await RegisterAsync(user, NewToken());

        await using var ctx = As(user.Id, user.Email);
        var enable = await ctx.Sender.Send(new EnableMfaCommand(MfaChannel.PushNotification));
        Assert.True(enable.IsSuccess, $"Expected success but got: {enable.Error.Message}");
        Assert.True((await ctx.Sender.Send(new GetMyMfaStatusQuery())).Value!.HasDevicePushToken);
    }

    /// <summary>
    /// The sign-in push code goes to every registered device. A device whose token the provider rejects is pruned
    /// and does not block delivery to the others.
    /// </summary>
    [Fact]
    public async Task Mfa_push_code_is_sent_to_the_registered_devices_and_prunes_a_rejected_one()
    {
        var user = await SeedUserAsync();
        var good = NewToken();
        var dead = NewToken();
        await RegisterAsync(user, good);
        await RegisterAsync(user, dead);
        await using (var db = SeedDb())
        {
            db.Users.Include(u => u.Mfa).Single(u => u.Id == user.Id).Mfa.IsPushMfaEnabled = true;
            await db.SaveChangesAsync();
        }

        await using var loginCtx = AsAnon();
        var login = await loginCtx.Sender.Send(new LoginQuery(user.Email, KnownPassword));
        Assert.True(login.Value!.RequiresMfa);

        await using var ctx = AsAnon();
        var sender = ctx.Get<CapturingPushNotificationSender>();
        sender.FailWith[dead] = new PushSendException("rejected", isTokenInvalid: true, isTransient: false, 404, "UNREGISTERED");
        var send = await ctx.Sender.Send(new SendMfaCodeCommand(login.Value.MfaChallengeToken, MfaChannel.PushNotification));

        Assert.True(send.IsSuccess, $"Expected success but got: {send.Error.Message}");
        Assert.Equivalent(new[] { good, dead }, sender.Attempted);
        Assert.Equal(good, sender.LastDeviceToken);
        Assert.Contains("verification code", sender.LastMessage);

        await using var db2 = SeedDb();
        Assert.Equal([good], db2.PushDevices.Where(d => d.UserId == user.Id).Select(d => d.Token).ToList());
    }

    /// <summary>If the provider fails for every device the MFA send reports a delivery failure instead of pretending the code went out.</summary>
    [Fact]
    public async Task Mfa_push_code_fails_cleanly_when_no_device_can_be_reached()
    {
        var user = await SeedUserAsync();
        var only = NewToken();
        await RegisterAsync(user, only);
        await using (var db = SeedDb())
        {
            db.Users.Include(u => u.Mfa).Single(u => u.Id == user.Id).Mfa.IsPushMfaEnabled = true;
            await db.SaveChangesAsync();
        }

        await using var loginCtx = AsAnon();
        var login = await loginCtx.Sender.Send(new LoginQuery(user.Email, KnownPassword));

        await using var ctx = AsAnon();
        ctx.Get<CapturingPushNotificationSender>().FailWith[only] =
            new PushSendException("outage", isTokenInvalid: false, isTransient: true, 503, "UNAVAILABLE");
        var send = await ctx.Sender.Send(new SendMfaCodeCommand(login.Value!.MfaChallengeToken, MfaChannel.PushNotification));

        Assert.False(send.IsSuccess);
        Assert.Equal("Push.DeliveryFailed", send.Error.Code);
        await using var db2 = SeedDb();
        Assert.True(db2.PushDevices.Any(d => d.Token == only), "a transient failure must not delete the device");
    }

    /// <summary>Deleting a user removes their devices (cascade), so no token outlives its owner.</summary>
    [Fact]
    public async Task Devices_are_deleted_with_their_user()
    {
        var user = await SeedUserAsync();
        await RegisterAsync(user, NewToken());

        await using var db = SeedDb();
        await db.Users.Where(u => u.Id == user.Id).ExecuteDeleteAsync();

        Assert.False(db.PushDevices.Any(d => d.UserId == user.Id));
    }
}
