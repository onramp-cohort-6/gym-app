using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Notifications;
using Core.Application.Features.Notifications.Commands.RunNotificationOutboxDispatch;
using Core.Application.Features.Notifications.Commands.SendNotification;
using Core.Domain.Identity;
using Core.Domain.Jobs;
using Core.Domain.Notifications;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Phase 10 — WhatsApp notifications against a real PostgreSQL: a notification with the WhatsApp channel queues one outbox row per
/// recipient with a usable phone number (rendered from the per-type template), the processor sends them through the strategy
/// dispatcher, failures that may succeed later retry with backoff, permanent ones and exhausted ones are dead-lettered, a service that is
/// not active refuses the channel, and the tracked dispatcher job, claim leases and purging behave.
/// </summary>
[Collection("Integration")]
public sealed class NotificationOutboxTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    // ── queueing ──────────────────────────────────────────────────────────────

    /// <summary>One outbox row per recipient with a usable number, rendered from the type's template; a recipient without a number or with an unusable one is skipped; an immediate dispatch is requested.</summary>
    [Fact]
    public async Task Sending_with_the_whatsapp_channel_queues_one_message_per_usable_phone_number()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        var withPhone = await SeedUserAsync(phones: [("+961", "03 123 456")]);
        var withE164 = await SeedUserAsync(phones: [("", "+1 (555) 123-4567")]);
        var noPhone = await SeedUserAsync();
        var badPhone = await SeedUserAsync(phones: [(null, "0551234567")]);   // no country information: never guessed

        await using var ctx = As(admin, "a@test.local");
        var result = await ctx.Sender.Send(Send(NotificationChannel.Internal | NotificationChannel.WhatsApp, NotificationType.Warning,
            [withPhone, withE164, noPhone, badPhone], link: "https://app.test/status"));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(1, ctx.Get<TestNotificationOutboxScheduler>().DispatchRequests);

        await using var db = SeedDb();
        var rows = await db.NotificationOutboxMessages.Where(m => m.NotificationId == result.Value).ToListAsync();
        Assert.Equal(2, rows.Count);
        Assert.Equal("+9613123456", rows.Single(r => r.UserId == withPhone).Recipient);
        Assert.Equal("+15551234567", rows.Single(r => r.UserId == withE164).Recipient);
        Assert.All(rows, r =>
        {
            Assert.Equal(NotificationOutboxStatus.Pending, r.Status);
            Assert.Equal(NotificationChannel.WhatsApp, r.Channel);
            Assert.Equal(0, r.AttemptCount);
            Assert.NotNull(r.NextAttemptAt);
            Assert.Equal("Warning: Deploy tonight\n\nBack in an hour.\n\nhttps://app.test/status", r.Body);
        });
        // The in-app inbox is unchanged: every recipient still gets a row.
        Assert.Equal(4, await db.UserNotifications.CountAsync(n => n.NotificationId == result.Value));
    }

    /// <summary>A notification without the WhatsApp flag queues nothing and requests no dispatch.</summary>
    [Fact]
    public async Task Sending_internal_only_queues_nothing()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        var recipient = await SeedUserAsync(phones: [("+1", "5551230001")]);

        await using var ctx = As(admin, "a@test.local");
        var result = await ctx.Sender.Send(Send(NotificationChannel.Internal, NotificationType.Info, [recipient]));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(0, ctx.Get<TestNotificationOutboxScheduler>().DispatchRequests);
        await using var db = SeedDb();
        Assert.False(await db.NotificationOutboxMessages.AnyAsync(m => m.NotificationId == result.Value));
    }

    /// <summary>While the WhatsApp service is not active the channel is refused with 403 Feature.Disabled and nothing is stored; the in-app channel still works.</summary>
    [Fact]
    public async Task The_whatsapp_channel_is_refused_while_the_service_is_inactive()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        var recipient = await SeedUserAsync(phones: [("+1", "5551230002")]);

        await using var inactive = AsWithInactiveServices(admin, "a@test.local");
        var refused = await inactive.Sender.Send(Send(NotificationChannel.Internal | NotificationChannel.WhatsApp, NotificationType.Info, [recipient]));
        Assert.False(refused.IsSuccess);
        Assert.Equal("Feature.Disabled", refused.Error.Code);

        await using var inApp = AsWithInactiveServices(admin, "a@test.local");
        var allowed = await inApp.Sender.Send(Send(NotificationChannel.Internal, NotificationType.Info, [recipient]));
        Assert.True(allowed.IsSuccess, allowed.Error?.Message);

        await using var db = SeedDb();
        Assert.False(await db.NotificationOutboxMessages.AnyAsync(m => m.UserId == recipient));
    }

    // ── delivery ──────────────────────────────────────────────────────────────

    /// <summary>A due message is sent through the WhatsApp strategy to the stored E.164 number and marked Sent.</summary>
    [Fact]
    public async Task A_due_message_is_sent_and_marked_sent()
    {
        var id = await SeedPendingMessageAsync("+15551230010", "Hello");

        await using var ctx = AsAnon();
        var summary = await ctx.Get<INotificationOutboxProcessor>().ProcessDueAsync();

        Assert.True(summary.Sent >= 1);
        var sent = ctx.Get<IWhatsAppSender>().As<CapturingWhatsAppSender>().Sent;
        Assert.Contains(sent, s => s.To == "+15551230010" && s.Message == "Hello");
        var row = await ReloadAsync(id);
        Assert.Equal(NotificationOutboxStatus.Sent, row.Status);
        Assert.Equal(1, row.AttemptCount);
        Assert.NotNull(row.CompletedAt);
        Assert.Null(row.NextAttemptAt);
        Assert.Null(row.LockedUntil);
    }

    /// <summary>A transient failure keeps the message Pending with a backoff; the next run after it is due succeeds.</summary>
    [Fact]
    public async Task A_transient_failure_retries_with_backoff_and_then_succeeds()
    {
        var id = await SeedPendingMessageAsync("+15551230011", "Retry me");

        await using (var first = AsAnon())
        {
            var sender = first.Get<IWhatsAppSender>().As<CapturingWhatsAppSender>();
            sender.FailWith = _ => new WhatsAppSendException("Twilio is rate limiting requests", isTransient: true, 429, "20429");
            await first.Get<INotificationOutboxProcessor>().ProcessDueAsync();
        }

        var afterFailure = await ReloadAsync(id);
        Assert.Equal(NotificationOutboxStatus.Pending, afterFailure.Status);
        Assert.Equal(1, afterFailure.AttemptCount);
        Assert.Equal("20429", afterFailure.LastErrorCode);
        Assert.Contains("rate limiting", afterFailure.LastError);
        Assert.InRange(afterFailure.NextAttemptAt!.Value - DateTimeOffset.UtcNow, TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(2));   // first backoff: 1 minute
        Assert.Null(afterFailure.LockedUntil);

        // Not due yet: a run right now does not touch it.
        await using (var early = AsAnon())
        {
            await early.Get<INotificationOutboxProcessor>().ProcessDueAsync();
            Assert.DoesNotContain(early.Get<IWhatsAppSender>().As<CapturingWhatsAppSender>().Sent, s => s.To == "+15551230011");
        }
        Assert.Equal(1, (await ReloadAsync(id)).AttemptCount);

        await MakeDueAsync(id);
        await using (var retry = AsAnon())
        {
            await retry.Get<INotificationOutboxProcessor>().ProcessDueAsync();
            Assert.Contains(retry.Get<IWhatsAppSender>().As<CapturingWhatsAppSender>().Sent, s => s.To == "+15551230011");
        }
        var done = await ReloadAsync(id);
        Assert.Equal(NotificationOutboxStatus.Sent, done.Status);
        Assert.Equal(2, done.AttemptCount);
    }

    /// <summary>Backoff grows: 1 min, 5 min, 30 min, 2 h between the first attempts.</summary>
    [Fact]
    public async Task Backoff_grows_between_attempts()
    {
        var id = await SeedPendingMessageAsync("+15551230012", "Grow");
        var waits = new List<TimeSpan>();

        for (var attempt = 1; attempt <= 4; attempt++)
        {
            await using var ctx = AsAnon();
            ctx.Get<IWhatsAppSender>().As<CapturingWhatsAppSender>().FailWith = _ => new WhatsAppSendException("down", isTransient: true, 503);
            await ctx.Get<INotificationOutboxProcessor>().ProcessDueAsync();
            var row = await ReloadAsync(id);
            Assert.Equal(attempt, row.AttemptCount);
            waits.Add(row.NextAttemptAt!.Value - DateTimeOffset.UtcNow);
            await MakeDueAsync(id);
        }

        Assert.InRange(waits[0], TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(2));
        Assert.InRange(waits[1], TimeSpan.FromMinutes(4), TimeSpan.FromMinutes(6));
        Assert.InRange(waits[2], TimeSpan.FromMinutes(29), TimeSpan.FromMinutes(31));
        Assert.InRange(waits[3], TimeSpan.FromMinutes(119), TimeSpan.FromMinutes(121));
    }

    /// <summary>A failure no retry can fix is dead-lettered on the first attempt with the provider code and a safe reason; it is never retried.</summary>
    [Fact]
    public async Task A_permanent_failure_is_dead_lettered_immediately()
    {
        await QuiesceAsync();
        var id = await SeedPendingMessageAsync("+15551230013", "Nobody home");

        await using (var ctx = AsAnon())
        {
            ctx.Get<IWhatsAppSender>().As<CapturingWhatsAppSender>().FailWith =
                _ => new WhatsAppSendException("WhatsApp send failed (HTTP 400, Twilio error 63003): the recipient number is not valid", isTransient: false, 400, "63003");
            var summary = await ctx.Get<INotificationOutboxProcessor>().ProcessDueAsync();
            Assert.True(summary.DeadLettered >= 1);
        }

        var row = await ReloadAsync(id);
        Assert.Equal(NotificationOutboxStatus.DeadLetter, row.Status);
        Assert.Equal("63003", row.LastErrorCode);
        Assert.Contains("63003", row.LastError);
        Assert.NotNull(row.CompletedAt);
        Assert.Null(row.NextAttemptAt);

        await using var again = AsAnon();
        await again.Get<INotificationOutboxProcessor>().ProcessDueAsync();
        Assert.Equal(0, again.Get<IWhatsAppSender>().As<CapturingWhatsAppSender>().Calls);
        Assert.Equal(1, (await ReloadAsync(id)).AttemptCount);
    }

    /// <summary>A message that keeps failing transiently is dead-lettered once it has used all its attempts (5 by default).</summary>
    [Fact]
    public async Task Exhausted_attempts_are_dead_lettered()
    {
        var id = await SeedPendingMessageAsync("+15551230014", "Never works");

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            await using var ctx = AsAnon();
            ctx.Get<IWhatsAppSender>().As<CapturingWhatsAppSender>().FailWith = _ => new WhatsAppSendException("down", isTransient: true, 503);
            await ctx.Get<INotificationOutboxProcessor>().ProcessDueAsync();
            var row = await ReloadAsync(id);
            Assert.Equal(attempt, row.AttemptCount);
            Assert.Equal(attempt < 5 ? NotificationOutboxStatus.Pending : NotificationOutboxStatus.DeadLetter, row.Status);
            if (row.Status == NotificationOutboxStatus.Pending) await MakeDueAsync(id);
        }

        Assert.Null((await ReloadAsync(id)).NextAttemptAt);
    }

    /// <summary>An unexpected exception from a provider is treated as transient and reported without leaking the exception text.</summary>
    [Fact]
    public async Task An_unexpected_exception_is_retried_and_only_its_type_is_recorded()
    {
        var id = await SeedPendingMessageAsync("+15551230015", "Boom");

        await using (var ctx = AsAnon())
        {
            ctx.Get<IWhatsAppSender>().As<CapturingWhatsAppSender>().FailWith = _ => new InvalidOperationException("secret detail +15551230015 token=abc");
            await ctx.Get<INotificationOutboxProcessor>().ProcessDueAsync();
        }

        var row = await ReloadAsync(id);
        Assert.Equal(NotificationOutboxStatus.Pending, row.Status);
        Assert.Equal("unexpected", row.LastErrorCode);
        Assert.DoesNotContain("secret detail", row.LastError);
        Assert.DoesNotContain("token=abc", row.LastError);
    }

    /// <summary>While the WhatsApp service is switched off, due messages are not sent; they stay Pending (counted attempt) and are sent once it is back.</summary>
    [Fact]
    public async Task Messages_wait_while_the_service_is_inactive()
    {
        var id = await SeedPendingMessageAsync("+15551230016", "Later");

        await using (var off = AsAnonWithInactiveServices())
        {
            await off.Get<INotificationOutboxProcessor>().ProcessDueAsync();
            Assert.Equal(0, off.Get<IWhatsAppSender>().As<CapturingWhatsAppSender>().Calls);
        }
        var waiting = await ReloadAsync(id);
        Assert.Equal(NotificationOutboxStatus.Pending, waiting.Status);
        Assert.Equal("Feature.Disabled", waiting.LastErrorCode);

        await MakeDueAsync(id);
        await using var on = AsAnon();
        await on.Get<INotificationOutboxProcessor>().ProcessDueAsync();
        Assert.Equal(NotificationOutboxStatus.Sent, (await ReloadAsync(id)).Status);
    }

    /// <summary>A message whose notification was deleted in the meantime is not sent; it is finished as skipped.</summary>
    [Fact]
    public async Task A_deleted_notification_is_not_sent()
    {
        var id = await SeedPendingMessageAsync("+15551230017", "Withdrawn");
        await using (var db = SeedDb())
        {
            var notificationId = (await db.NotificationOutboxMessages.SingleAsync(m => m.Id == id)).NotificationId;
            await db.Notifications.Where(n => n.Id == notificationId).ExecuteUpdateAsync(s => s.SetProperty(n => n.IsDeleted, true));
        }

        await using var ctx = AsAnon();
        var summary = await ctx.Get<INotificationOutboxProcessor>().ProcessDueAsync();

        Assert.True(summary.Skipped >= 1);
        Assert.DoesNotContain(ctx.Get<IWhatsAppSender>().As<CapturingWhatsAppSender>().Sent, s => s.To == "+15551230017");
        var row = await ReloadAsync(id);
        Assert.Equal(NotificationOutboxStatus.DeadLetter, row.Status);
        Assert.Contains("deleted or expired", row.LastError);
    }

    /// <summary>A message claimed by another worker (lease in the future) is left alone, so it can never be sent twice at once.</summary>
    [Fact]
    public async Task A_claimed_message_is_not_sent_by_a_second_worker()
    {
        var id = await SeedPendingMessageAsync("+15551230018", "Held");
        await using (var db = SeedDb())
        {
            await db.NotificationOutboxMessages.Where(m => m.Id == id)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.LockedUntil, DateTimeOffset.UtcNow.AddMinutes(5)));
        }

        await using var ctx = AsAnon();
        await ctx.Get<INotificationOutboxProcessor>().ProcessDueAsync();

        Assert.DoesNotContain(ctx.Get<IWhatsAppSender>().As<CapturingWhatsAppSender>().Sent, s => s.To == "+15551230018");
        Assert.Equal(0, (await ReloadAsync(id)).AttemptCount);
    }

    // ── purge, job, definition ────────────────────────────────────────────────

    /// <summary>Finished messages past the retention window are purged; recent finished and pending ones stay.</summary>
    [Fact]
    public async Task Old_finished_messages_are_purged()
    {
        var old = await SeedPendingMessageAsync("+15551230020", "Old");
        var recent = await SeedPendingMessageAsync("+15551230021", "Recent");
        var pending = await SeedPendingMessageAsync("+15551230022", "Pending");
        await using (var db = SeedDb())
        {
            var longAgo = DateTimeOffset.UtcNow.AddDays(-90);
            await db.NotificationOutboxMessages.Where(m => m.Id == old)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.Status, NotificationOutboxStatus.Sent).SetProperty(m => m.CompletedAt, longAgo));
            await db.NotificationOutboxMessages.Where(m => m.Id == recent)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.Status, NotificationOutboxStatus.DeadLetter).SetProperty(m => m.CompletedAt, DateTimeOffset.UtcNow.AddDays(-1)));
        }

        await using var ctx = AsAnon();
        var purged = await ctx.Get<INotificationOutboxProcessor>().PurgeOldAsync();

        Assert.True(purged >= 1);
        await using var check = SeedDb();
        Assert.False(await check.NotificationOutboxMessages.AnyAsync(m => m.Id == old));
        Assert.True(await check.NotificationOutboxMessages.AnyAsync(m => m.Id == recent));
        Assert.True(await check.NotificationOutboxMessages.AnyAsync(m => m.Id == pending));
    }

    /// <summary>The tracked job body sends what is due and reports how many messages it handled.</summary>
    [Fact]
    public async Task The_dispatch_command_sends_due_messages()
    {
        var id = await SeedPendingMessageAsync("+15551230030", "Via job");

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new RunNotificationOutboxDispatchCommand());

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.True(result.Value >= 1);
        Assert.Equal(NotificationOutboxStatus.Sent, (await ReloadAsync(id)).Status);
    }

    /// <summary>The dispatcher job exists as a seeded, enabled, every-minute definition with the stable id, .</summary>
    [Fact]
    public async Task The_dispatcher_job_definition_is_seeded()
    {
        await using var db = SeedDb();

        var definition = await db.JobDefinitions.SingleAsync(d => d.Key == "NotificationOutboxDispatch");

        Assert.Equal(JobDefinition.NotificationOutboxDispatchId, definition.Id);
        Assert.Equal(Guid.Parse("00000000-0000-0000-0000-000000001940"), definition.Id);
        Assert.True(definition.IsEnabled);
        Assert.Equal("* * * * *", definition.CronExpression);
    }

    // ── helpers ───────────────────────────────────────────────────────────────

    private static SendNotificationCommand Send(
        NotificationChannel channels, NotificationType type, List<Guid> userIds, string? link = null) =>
        new(Title: "Deploy tonight", Body: "Back in an hour.", Type: type, Icon: null, Link: link, Metadata: null, Channels: channels,
            Targeting: new NotificationTargeting(TargetScope.ByUser, null, userIds), ScheduledAt: null, ExpiresAt: null);

    private async Task<Guid> SeedUserAsync(bool platformAdmin = false, (string? Dial, string Number)[]? phones = null)
    {
        var id = Guid.NewGuid();
        await using var db = SeedDb();
        var user = new User
        {
            Id = id, Email = $"u-{Uid()}@test.local", FirstName = "U", PasswordHash = "x", IsActive = true, IsPlatformAdmin = platformAdmin,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        foreach (var (dial, number) in phones ?? [])
            user.PhoneNumbers.Add(new PhoneNumber { Id = Guid.NewGuid(), UserId = id, DialCode = dial, Number = number });
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return id;
    }

    /// <summary>A notification plus one Pending, due outbox row for the given number and text.</summary>
    private async Task<Guid> SeedPendingMessageAsync(string recipient, string body)
    {
        var userId = await SeedUserAsync();
        var notificationId = Guid.NewGuid();
        var messageId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        await using var db = SeedDb();
        db.Notifications.Add(new Notification
        {
            Id = notificationId, Title = "T", Body = "B", Type = NotificationType.Info, Channels = NotificationChannel.WhatsApp,
            TargetScope = TargetScope.ByUser, SentAt = now, CreatedByUserId = userId,
        });
        db.NotificationOutboxMessages.Add(new NotificationOutboxMessage
        {
            Id = messageId, NotificationId = notificationId, UserId = userId, Channel = NotificationChannel.WhatsApp, Recipient = recipient,
            Body = body, Status = NotificationOutboxStatus.Pending, NextAttemptAt = now.AddSeconds(-5), CreatedAt = now,
        });
        await db.SaveChangesAsync();
        return messageId;
    }

    /// <summary>Finishes every Pending row left behind by other tests, so a run only sees the rows the test seeds.</summary>
    private async Task QuiesceAsync()
    {
        await using var db = SeedDb();
        await db.NotificationOutboxMessages.Where(m => m.Status == NotificationOutboxStatus.Pending)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.Status, NotificationOutboxStatus.DeadLetter));
    }

    private async Task MakeDueAsync(Guid id)
    {
        await using var db = SeedDb();
        await db.NotificationOutboxMessages.Where(m => m.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.NextAttemptAt, DateTimeOffset.UtcNow.AddSeconds(-1)));
    }

    private async Task<NotificationOutboxMessage> ReloadAsync(Guid id)
    {
        await using var db = SeedDb();
        return await db.NotificationOutboxMessages.AsNoTracking().SingleAsync(m => m.Id == id);
    }
}
