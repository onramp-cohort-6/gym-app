using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Webhooks;
using Core.Application.Features.Webhooks.Commands.CreateWebhook;
using Core.Application.Features.Webhooks.Commands.DeleteWebhook;
using Core.Application.Features.Webhooks.Commands.RotateWebhookSecret;
using Core.Application.Features.Webhooks.Commands.RunWebhookDeliveryDispatch;
using Core.Application.Features.Webhooks.Commands.SendWebhookTestEvent;
using Core.Application.Features.Webhooks.Commands.UpdateWebhook;
using Core.Application.Features.Webhooks.Common;
using Core.Application.Features.Webhooks.Queries.GetWebhook;
using Core.Application.Features.Webhooks.Queries.GetWebhookDeliveries;
using Core.Application.Features.Webhooks.Queries.GetWebhookDelivery;
using Core.Application.Features.Webhooks.Queries.GetWebhookEventTypes;
using Core.Application.Features.Webhooks.Queries.GetWebhooks;
using Core.Application.Features.Workspaces.Commands.UpdateWorkspace;
using Core.Domain.Identity;
using Core.Domain.Webhooks;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Phase 14 — outbound webhooks against a real PostgreSQL and a real loopback "customer endpoint" (<see cref="FakeWebhookReceiver"/>):
/// management by workspace admins, one-time secret reveal, event emission from a real domain action, signed delivery,
/// retry with backoff, dead-lettering and auto-disable, the test event, the delivery log, claim leases and purging.
/// </summary>
[Collection("Integration")]
public sealed class WebhookTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly string[] Renamed = [WebhookEventCatalog.Types.WorkspaceRenamed];

    // ── management ────────────────────────────────────────────────────────────

    /// <summary>Create returns the plain secret exactly once; the database holds only ciphertext and the list shows only the hint.</summary>
    [Fact]
    public async Task Create_reveals_the_secret_once_and_stores_it_protected()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        using var receiver = new FakeWebhookReceiver();

        var created = await CreateWebhookAsync(adminId, workspaceId, receiver.Url, Renamed);

        Assert.StartsWith("whsec_", created.Secret);
        Assert.Equal(WebhookSecret.Hint(created.Secret), created.Webhook.SecretHint);
        await using var db = SeedDb();
        var row = await db.WebhookSubscriptions.SingleAsync(s => s.Id == created.Webhook.Id);
        Assert.DoesNotContain(created.Secret, row.SecretEncrypted);
        Assert.NotEqual(created.Secret, row.SecretEncrypted);
        await using var ctx = As(adminId);
        Assert.Equal(created.Secret, ctx.Get<IWebhookSecretProtector>().Decrypt(row.SecretEncrypted));

        var list = await ctx.Sender.Send(new GetWebhooksQuery(workspaceId));
        var item = Assert.Single(list.Value!);
        Assert.Equal(created.Webhook.SecretHint, item.SecretHint);
        Assert.True(item.IsEnabled);
        Assert.Equal(Renamed, item.EventTypes);
    }

    /// <summary>Create refuses an unknown event type, an empty subscription, a blank name and an unsafe URL, with field errors.</summary>
    [Fact]
    public async Task Create_validates_event_types_name_and_url()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();

        await using var ctx = As(adminId);
        var unknown = await ctx.Sender.Send(new CreateWebhookCommand(workspaceId, "x", "http://127.0.0.1:1/h", ["nope.event"]));
        var none = await ctx.Sender.Send(new CreateWebhookCommand(workspaceId, "x", "http://127.0.0.1:1/h", []));
        var blank = await ctx.Sender.Send(new CreateWebhookCommand(workspaceId, " ", "http://127.0.0.1:1/h", Renamed));
        var badUrl = await ctx.Sender.Send(new CreateWebhookCommand(workspaceId, "x", "not a url", Renamed));

        Assert.All(new[] { unknown, none, blank, badUrl }, r => Assert.False(r.IsSuccess));
        Assert.Equal("Validation.Failed", unknown.Error!.Code);
        Assert.Equal("Validation.Failed", none.Error!.Code);
        Assert.Equal("Validation.Failed", blank.Error!.Code);
        Assert.Equal("Webhook.UrlInvalid", badUrl.Error!.Code);
    }

    /// <summary>A plain member and an admin of a different workspace are refused every webhook operation (Workspace.NotAdmin); a platform admin is allowed.</summary>
    [Fact]
    public async Task Only_admins_of_the_workspace_and_platform_admins_can_manage_webhooks()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        var (otherAdminId, _) = await SeedAdminWorkspaceAsync();
        var memberId = await SeedMemberAsync(workspaceId);
        var platformAdminId = await SeedPlatformAdminAsync();
        using var receiver = new FakeWebhookReceiver();
        var created = await CreateWebhookAsync(adminId, workspaceId, receiver.Url, Renamed);

        foreach (var outsider in new[] { memberId, otherAdminId })
        {
            await using var ctx = As(outsider);
            Assert.Equal("Workspace.NotAdmin", (await ctx.Sender.Send(new GetWebhooksQuery(workspaceId))).Error!.Code);
            Assert.Equal("Workspace.NotAdmin", (await ctx.Sender.Send(new CreateWebhookCommand(workspaceId, "x", receiver.Url, Renamed))).Error!.Code);
            Assert.Equal("Workspace.NotAdmin", (await ctx.Sender.Send(new DeleteWebhookCommand(workspaceId, created.Webhook.Id))).Error!.Code);
            Assert.Equal("Workspace.NotAdmin", (await ctx.Sender.Send(new RotateWebhookSecretCommand(workspaceId, created.Webhook.Id))).Error!.Code);
            Assert.Equal("Workspace.NotAdmin", (await ctx.Sender.Send(new SendWebhookTestEventCommand(workspaceId, created.Webhook.Id))).Error!.Code);
            Assert.Equal("Workspace.NotAdmin", (await ctx.Sender.Send(new GetWebhookEventTypesQuery(workspaceId))).Error!.Code);
        }

        await using var platform = As(platformAdminId);
        Assert.Single((await platform.Sender.Send(new GetWebhooksQuery(workspaceId))).Value!);
    }

    /// <summary>An endpoint belongs to one workspace: another workspace's admin cannot reach it by id (the id is looked up inside the workspace).</summary>
    [Fact]
    public async Task A_webhook_id_from_another_workspace_is_not_found()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        var (otherAdminId, otherWorkspaceId) = await SeedAdminWorkspaceAsync();
        using var receiver = new FakeWebhookReceiver();
        var created = await CreateWebhookAsync(adminId, workspaceId, receiver.Url, Renamed);

        await using var ctx = As(otherAdminId);
        Assert.Equal("Webhook.NotFound", (await ctx.Sender.Send(new GetWebhookQuery(otherWorkspaceId, created.Webhook.Id))).Error!.Code);
        Assert.Equal("Webhook.NotFound", (await ctx.Sender.Send(new DeleteWebhookCommand(otherWorkspaceId, created.Webhook.Id))).Error!.Code);
    }

    /// <summary>A workspace may hold at most ten endpoints; the eleventh is a conflict.</summary>
    [Fact]
    public async Task A_workspace_is_limited_to_ten_webhooks()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        for (var i = 0; i < 10; i++)
            await CreateWebhookAsync(adminId, workspaceId, $"http://127.0.0.1:{20000 + i}/h", Renamed);

        await using var ctx = As(adminId);
        var eleventh = await ctx.Sender.Send(new CreateWebhookCommand(workspaceId, "one too many", "http://127.0.0.1:20999/h", Renamed));

        Assert.False(eleventh.IsSuccess);
        Assert.Equal("Webhook.LimitReached", eleventh.Error!.Code);
    }

    /// <summary>Update changes name, URL, events and the enabled flag; rotate gives a new secret that differs from the old one and is the one deliveries are signed with.</summary>
    [Fact]
    public async Task Update_and_rotate_change_the_endpoint_and_the_signing_secret()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        using var first = new FakeWebhookReceiver();
        using var second = new FakeWebhookReceiver();
        var created = await CreateWebhookAsync(adminId, workspaceId, first.Url, Renamed);

        await using var ctx = As(adminId);
        var updated = await ctx.Sender.Send(new UpdateWebhookCommand(
            workspaceId, created.Webhook.Id, "Renamed endpoint", second.Url, [WebhookEventCatalog.Types.WorkspaceRenamed, WebhookEventCatalog.Types.MemberRemoved], false));
        Assert.True(updated.IsSuccess, updated.Error?.Message);
        Assert.Equal("Renamed endpoint", updated.Value!.Name);
        Assert.Equal(second.Url, updated.Value.Url);
        Assert.False(updated.Value.IsEnabled);
        Assert.Equal(2, updated.Value.EventTypes.Count);

        var rotated = await ctx.Sender.Send(new RotateWebhookSecretCommand(workspaceId, created.Webhook.Id));
        Assert.True(rotated.IsSuccess, rotated.Error?.Message);
        Assert.NotEqual(created.Secret, rotated.Value!.Secret);
        Assert.NotEqual(created.Webhook.SecretHint, rotated.Value.Webhook.SecretHint);

        // Turn it back on and send a test event: it must verify with the NEW secret only.
        await ctx.Sender.Send(new UpdateWebhookCommand(workspaceId, created.Webhook.Id, "Renamed endpoint", second.Url, Renamed, true));
        await using var testCtx = As(adminId);
        var test = await testCtx.Sender.Send(new SendWebhookTestEventCommand(workspaceId, created.Webhook.Id));
        Assert.True(test.IsSuccess, test.Error?.Message);
        var request = Assert.Single(second.Requests);
        Assert.True(Verify(rotated.Value.Secret, request));
        Assert.False(Verify(created.Secret, request));
    }

    /// <summary>Delete removes the endpoint together with its deliveries and attempts.</summary>
    [Fact]
    public async Task Delete_removes_the_endpoint_its_deliveries_and_attempts()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        using var receiver = new FakeWebhookReceiver();
        var created = await CreateWebhookAsync(adminId, workspaceId, receiver.Url, Renamed);
        await using (var test = As(adminId))
            await test.Sender.Send(new SendWebhookTestEventCommand(workspaceId, created.Webhook.Id));

        await using var ctx = As(adminId);
        var deleted = await ctx.Sender.Send(new DeleteWebhookCommand(workspaceId, created.Webhook.Id));

        Assert.True(deleted.IsSuccess, deleted.Error?.Message);
        await using var db = SeedDb();
        Assert.False(await db.WebhookSubscriptions.AnyAsync(s => s.Id == created.Webhook.Id));
        Assert.False(await db.WebhookDeliveries.AnyAsync(d => d.WebhookSubscriptionId == created.Webhook.Id));
    }

    /// <summary>The event catalog lists every documented event type for an admin.</summary>
    [Fact]
    public async Task The_event_catalog_lists_the_documented_events()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();

        await using var ctx = As(adminId);
        var result = await ctx.Sender.Send(new GetWebhookEventTypesQuery(workspaceId));

        Assert.True(result.IsSuccess);
        Assert.Equal(WebhookEventCatalog.All.Count, result.Value!.Count);
        Assert.Contains(result.Value, e => e.Key == "user.created");
        Assert.DoesNotContain(result.Value, e => e.Key == WebhookEventCatalog.Types.Test);
    }

    // ── events and delivery ───────────────────────────────────────────────────

    /// <summary>
    /// A real domain action (renaming the workspace) queues a delivery for the subscribed endpoint only, hands it to the job engine,
    /// and when it runs the endpoint receives one signed POST whose body names the event; the delivery ends Succeeded with one attempt.
    /// </summary>
    [Fact]
    public async Task A_real_event_is_delivered_signed_to_the_subscribed_endpoint_only()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        using var subscribed = new FakeWebhookReceiver();
        using var otherEvent = new FakeWebhookReceiver();
        using var disabled = new FakeWebhookReceiver();
        var hook = await CreateWebhookAsync(adminId, workspaceId, subscribed.Url, Renamed);
        await CreateWebhookAsync(adminId, workspaceId, otherEvent.Url, [WebhookEventCatalog.Types.MemberRemoved]);
        var off = await CreateWebhookAsync(adminId, workspaceId, disabled.Url, Renamed);
        await using (var offCtx = As(adminId))
            await offCtx.Sender.Send(new UpdateWebhookCommand(workspaceId, off.Webhook.Id, "off", disabled.Url, Renamed, false));

        await using var ctx = As(adminId);
        var scheduler = ctx.Get<TestWebhookDeliveryScheduler>();
        var renamed = await ctx.Sender.Send(new UpdateWorkspaceCommand(workspaceId, $"Renamed-{Uid()}"));
        Assert.True(renamed.IsSuccess, renamed.Error?.Message);

        var delivery = await SingleDeliveryAsync(hook.Webhook.Id);
        Assert.Equal(WebhookDeliveryStatus.Pending, delivery.Status);
        Assert.Equal([delivery.Id], scheduler.Enqueued);

        await ProcessAsync(delivery.Id);

        var request = Assert.Single(subscribed.Requests);
        Assert.Equal("POST", request.Method);
        Assert.Equal("workspace.renamed", request.Headers["X-Webhook-Event"]);
        Assert.Equal(delivery.Id.ToString(), request.Headers["X-Webhook-Delivery"]);
        Assert.True(Verify(hook.Secret, request), "the signature must verify with the endpoint's secret");
        using (var body = JsonDocument.Parse(request.Body))
        {
            Assert.Equal("workspace.renamed", body.RootElement.GetProperty("type").GetString());
            Assert.Equal(workspaceId, body.RootElement.GetProperty("workspaceId").GetGuid());
            Assert.Equal(adminId, body.RootElement.GetProperty("data").GetProperty("performedBy").GetGuid());
        }
        Assert.Empty(otherEvent.Requests);
        Assert.Empty(disabled.Requests);

        var done = await SingleDeliveryAsync(hook.Webhook.Id);
        Assert.Equal(WebhookDeliveryStatus.Succeeded, done.Status);
        Assert.Equal(1, done.AttemptCount);
        Assert.Equal(200, done.LastStatusCode);
        Assert.NotNull(done.CompletedAt);
        await using var db = SeedDb();
        Assert.Single(await db.WebhookDeliveryAttempts.Where(a => a.WebhookDeliveryId == delivery.Id).ToListAsync());
        Assert.False(await db.WebhookDeliveries.AnyAsync(d => d.WebhookSubscriptionId == off.Webhook.Id));
    }

    /// <summary>An event in one workspace never reaches another workspace's endpoints.</summary>
    [Fact]
    public async Task Events_are_scoped_to_their_workspace()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        var (otherAdminId, otherWorkspaceId) = await SeedAdminWorkspaceAsync();
        using var mine = new FakeWebhookReceiver();
        using var theirs = new FakeWebhookReceiver();
        var myHook = await CreateWebhookAsync(adminId, workspaceId, mine.Url, Renamed);
        var theirHook = await CreateWebhookAsync(otherAdminId, otherWorkspaceId, theirs.Url, Renamed);

        await using var ctx = As(adminId);
        await ctx.Sender.Send(new UpdateWorkspaceCommand(workspaceId, $"Mine-{Uid()}"));

        Assert.Single(await DeliveriesAsync(myHook.Webhook.Id));
        Assert.Empty(await DeliveriesAsync(theirHook.Webhook.Id));
    }

    /// <summary>
    /// A failing endpoint is retried with the documented backoff (1 min, then 5 min) and, after the last attempt (6), the delivery is
    /// dead-lettered with every attempt recorded and the endpoint's failure streak raised.
    /// </summary>
    [Fact]
    public async Task A_failing_endpoint_is_retried_with_backoff_then_dead_lettered()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        using var receiver = new FakeWebhookReceiver { Respond = _ => new FakeResponse(500) };
        var hook = await CreateWebhookAsync(adminId, workspaceId, receiver.Url, Renamed);
        await using (var ctx = As(adminId))
            await ctx.Sender.Send(new UpdateWorkspaceCommand(workspaceId, $"Fail-{Uid()}"));
        var id = (await SingleDeliveryAsync(hook.Webhook.Id)).Id;

        await ProcessAsync(id);
        var afterFirst = await GetDeliveryAsync(id);
        Assert.Equal(WebhookDeliveryStatus.Pending, afterFirst.Status);
        Assert.Equal(1, afterFirst.AttemptCount);
        Assert.Equal(500, afterFirst.LastStatusCode);
        Assert.InRange((afterFirst.NextAttemptAt!.Value - afterFirst.LastAttemptAt!.Value).TotalSeconds, 59, 61);

        // Not due yet: processing again before the backoff has passed does nothing.
        await ProcessAsync(id);
        Assert.Equal(1, (await GetDeliveryAsync(id)).AttemptCount);

        await MakeDueAsync(id);
        await ProcessAsync(id);
        var afterSecond = await GetDeliveryAsync(id);
        Assert.Equal(2, afterSecond.AttemptCount);
        Assert.InRange((afterSecond.NextAttemptAt!.Value - afterSecond.LastAttemptAt!.Value).TotalSeconds, 299, 301);

        for (var attempt = 3; attempt <= 6; attempt++)
        {
            await MakeDueAsync(id);
            await ProcessAsync(id);
        }

        var dead = await GetDeliveryAsync(id);
        Assert.Equal(WebhookDeliveryStatus.DeadLetter, dead.Status);
        Assert.Equal(6, dead.AttemptCount);
        Assert.Null(dead.NextAttemptAt);
        Assert.NotNull(dead.CompletedAt);
        Assert.Contains("500", dead.LastError);
        Assert.Equal(6, receiver.Requests.Count);

        await using var db = SeedDb();
        var attempts = await db.WebhookDeliveryAttempts.Where(a => a.WebhookDeliveryId == id).OrderBy(a => a.AttemptNumber).ToListAsync();
        Assert.Equal([1, 2, 3, 4, 5, 6], attempts.Select(a => a.AttemptNumber));
        Assert.All(attempts, a => Assert.Equal(500, a.StatusCode));
        Assert.Contains("receiver says no", attempts[0].ResponseSnippet);
        var subscription = await db.WebhookSubscriptions.SingleAsync(s => s.Id == hook.Webhook.Id);
        Assert.Equal(1, subscription.ConsecutiveFailures);
        Assert.True(subscription.IsEnabled);
    }

    /// <summary>A delivery that fails once and then succeeds ends Succeeded after two attempts and does not raise the failure streak.</summary>
    [Fact]
    public async Task A_delivery_that_recovers_on_retry_succeeds()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        using var receiver = new FakeWebhookReceiver { Respond = n => new FakeResponse(n == 1 ? 503 : 200) };
        var hook = await CreateWebhookAsync(adminId, workspaceId, receiver.Url, Renamed);
        await using (var ctx = As(adminId))
            await ctx.Sender.Send(new UpdateWorkspaceCommand(workspaceId, $"Recover-{Uid()}"));
        var id = (await SingleDeliveryAsync(hook.Webhook.Id)).Id;

        await ProcessAsync(id);
        await MakeDueAsync(id);
        await ProcessAsync(id);

        var done = await GetDeliveryAsync(id);
        Assert.Equal(WebhookDeliveryStatus.Succeeded, done.Status);
        Assert.Equal(2, done.AttemptCount);
        await using var db = SeedDb();
        var subscription = await db.WebhookSubscriptions.SingleAsync(s => s.Id == hook.Webhook.Id);
        Assert.Equal(0, subscription.ConsecutiveFailures);
        Assert.NotNull(subscription.LastSuccessAt);
        // Same body on both attempts (only timestamp and signature are fresh).
        Assert.Equal(2, receiver.Requests.Select(r => r.Body).Count());
        Assert.Single(receiver.Requests.Select(r => r.Body).Distinct());
    }

    /// <summary>After ten dead-lettered deliveries in a row the endpoint is switched off automatically, with a reason, and further events are no longer queued for it.</summary>
    [Fact]
    public async Task An_endpoint_is_disabled_automatically_after_ten_consecutive_failures()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        using var receiver = new FakeWebhookReceiver { Respond = _ => new FakeResponse(500) };
        var hook = await CreateWebhookAsync(adminId, workspaceId, receiver.Url, Renamed);
        await using (var seed = SeedDb())
        {
            await seed.WebhookSubscriptions.Where(s => s.Id == hook.Webhook.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.ConsecutiveFailures, 9));
        }
        await using (var ctx = As(adminId))
            await ctx.Sender.Send(new UpdateWorkspaceCommand(workspaceId, $"Streak-{Uid()}"));
        var id = (await SingleDeliveryAsync(hook.Webhook.Id)).Id;
        await using (var seed = SeedDb())
        {
            // Skip straight to the last attempt.
            await seed.WebhookDeliveries.Where(d => d.Id == id).ExecuteUpdateAsync(d => d.SetProperty(x => x.AttemptCount, 5));
        }

        await ProcessAsync(id);

        await using var db = SeedDb();
        var subscription = await db.WebhookSubscriptions.SingleAsync(s => s.Id == hook.Webhook.Id);
        Assert.False(subscription.IsEnabled);
        Assert.Equal(10, subscription.ConsecutiveFailures);
        Assert.Contains("automatically", subscription.DisabledReason);
        Assert.True(await db.ActivityLogs.AnyAsync(a => a.EntityId == hook.Webhook.Id && a.Action == "AutoDisabled"));

        await using var again = As(adminId);
        await again.Sender.Send(new UpdateWorkspaceCommand(workspaceId, $"After-{Uid()}"));
        Assert.Single(await DeliveriesAsync(hook.Webhook.Id));

        // An admin turns it back on: the streak and the reason are cleared.
        await using var reenable = As(adminId);
        var on = await reenable.Sender.Send(new UpdateWebhookCommand(workspaceId, hook.Webhook.Id, hook.Webhook.Name, receiver.Url, Renamed, true));
        Assert.True(on.IsSuccess, on.Error?.Message);
        Assert.Null(on.Value!.DisabledReason);
        Assert.Equal(0, on.Value.ConsecutiveFailures);
    }

    /// <summary>A delivery whose endpoint was disabled while it waited is not sent: it is closed as a dead letter with that reason and the receiver sees nothing.</summary>
    [Fact]
    public async Task A_waiting_delivery_of_a_disabled_endpoint_is_not_sent()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        using var receiver = new FakeWebhookReceiver();
        var hook = await CreateWebhookAsync(adminId, workspaceId, receiver.Url, Renamed);
        await using (var ctx = As(adminId))
            await ctx.Sender.Send(new UpdateWorkspaceCommand(workspaceId, $"Off-{Uid()}"));
        var id = (await SingleDeliveryAsync(hook.Webhook.Id)).Id;
        await using (var ctx = As(adminId))
            await ctx.Sender.Send(new UpdateWebhookCommand(workspaceId, hook.Webhook.Id, hook.Webhook.Name, receiver.Url, Renamed, false));

        await ProcessAsync(id);

        var delivery = await GetDeliveryAsync(id);
        Assert.Equal(WebhookDeliveryStatus.DeadLetter, delivery.Status);
        Assert.Equal(0, delivery.AttemptCount);
        Assert.Contains("disabled", delivery.LastError);
        Assert.Empty(receiver.Requests);
    }

    /// <summary>Two workers racing for one delivery send it once: the claim lease lets only the first through.</summary>
    [Fact]
    public async Task Two_workers_never_send_the_same_delivery_twice()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        using var receiver = new FakeWebhookReceiver { Respond = _ => new FakeResponse(200, Delay: TimeSpan.FromMilliseconds(600)) };
        var hook = await CreateWebhookAsync(adminId, workspaceId, receiver.Url, Renamed);
        await using (var ctx = As(adminId))
            await ctx.Sender.Send(new UpdateWorkspaceCommand(workspaceId, $"Race-{Uid()}"));
        var id = (await SingleDeliveryAsync(hook.Webhook.Id)).Id;

        await Task.WhenAll(ProcessAsync(id), ProcessAsync(id), ProcessAsync(id));

        Assert.Single(receiver.Requests);
        Assert.Equal(1, (await GetDeliveryAsync(id)).AttemptCount);
    }

    /// <summary>The tracked dispatcher job body picks up due deliveries (the safety net for a lost immediate job) and returns how many it handled.</summary>
    [Fact]
    public async Task The_dispatcher_command_delivers_due_deliveries()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        using var receiver = new FakeWebhookReceiver();
        var hook = await CreateWebhookAsync(adminId, workspaceId, receiver.Url, Renamed);
        await using (var ctx = As(adminId))
            await ctx.Sender.Send(new UpdateWorkspaceCommand(workspaceId, $"Dispatch-{Uid()}"));
        // Isolate from deliveries other tests left waiting in the shared database.
        await using (var seed = SeedDb())
        {
            await seed.WebhookDeliveries.Where(d => d.Status == WebhookDeliveryStatus.Pending && d.WebhookSubscriptionId != hook.Webhook.Id)
                .ExecuteUpdateAsync(d => d.SetProperty(x => x.Status, WebhookDeliveryStatus.DeadLetter));
        }

        await using var runCtx = AsAnon();
        var result = await runCtx.Sender.Send(new RunWebhookDeliveryDispatchCommand());

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(1, result.Value);
        Assert.Single(receiver.Requests);
        Assert.Equal(WebhookDeliveryStatus.Succeeded, (await SingleDeliveryAsync(hook.Webhook.Id)).Status);
    }

    /// <summary>The "send test event" action sends a signed webhook.test right away, returns the delivery with its outcome, and leaves a record in the log.</summary>
    [Fact]
    public async Task The_test_event_is_sent_immediately_and_returns_the_outcome()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        using var receiver = new FakeWebhookReceiver();
        var hook = await CreateWebhookAsync(adminId, workspaceId, receiver.Url, Renamed);

        await using var ctx = As(adminId);
        var result = await ctx.Sender.Send(new SendWebhookTestEventCommand(workspaceId, hook.Webhook.Id));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal("Succeeded", result.Value!.Delivery.Status);
        Assert.True(result.Value.Delivery.IsTest);
        Assert.Equal("webhook.test", result.Value.Delivery.EventType);
        Assert.Equal(200, result.Value.Delivery.LastStatusCode);
        Assert.Single(result.Value.Attempts);
        var request = Assert.Single(receiver.Requests);
        Assert.Equal("webhook.test", request.Headers["X-Webhook-Event"]);
        Assert.True(Verify(hook.Secret, request));
        Assert.Single(await DeliveriesAsync(hook.Webhook.Id));
    }

    /// <summary>A failing test event is reported once (no retries) and never counts against the endpoint's health.</summary>
    [Fact]
    public async Task A_failed_test_event_is_not_retried_and_does_not_hurt_the_endpoint()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        using var receiver = new FakeWebhookReceiver { Respond = _ => new FakeResponse(500) };
        var hook = await CreateWebhookAsync(adminId, workspaceId, receiver.Url, Renamed);

        await using var ctx = As(adminId);
        var result = await ctx.Sender.Send(new SendWebhookTestEventCommand(workspaceId, hook.Webhook.Id));

        Assert.True(result.IsSuccess);
        Assert.Equal("DeadLetter", result.Value!.Delivery.Status);
        Assert.Equal(500, result.Value.Delivery.LastStatusCode);
        Assert.Single(receiver.Requests);
        await using var db = SeedDb();
        var subscription = await db.WebhookSubscriptions.SingleAsync(s => s.Id == hook.Webhook.Id);
        Assert.Equal(0, subscription.ConsecutiveFailures);
        Assert.True(subscription.IsEnabled);
    }

    /// <summary>Test events are rate limited per endpoint: the sixth within a minute is refused (Webhook.TestTooFrequent).</summary>
    [Fact]
    public async Task Test_events_are_rate_limited()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        using var receiver = new FakeWebhookReceiver();
        var hook = await CreateWebhookAsync(adminId, workspaceId, receiver.Url, Renamed);

        for (var i = 0; i < 5; i++)
        {
            await using var ctx = As(adminId);
            Assert.True((await ctx.Sender.Send(new SendWebhookTestEventCommand(workspaceId, hook.Webhook.Id))).IsSuccess);
        }

        await using var sixth = As(adminId);
        var refused = await sixth.Sender.Send(new SendWebhookTestEventCommand(workspaceId, hook.Webhook.Id));
        Assert.False(refused.IsSuccess);
        Assert.Equal("Webhook.TestTooFrequent", refused.Error!.Code);
        Assert.Equal(5, receiver.Requests.Count);
    }

    // ── delivery log ──────────────────────────────────────────────────────────

    /// <summary>The delivery list is newest first, paged and filterable by status; the detail shows the exact payload and every attempt; ids from other endpoints are not found.</summary>
    [Fact]
    public async Task The_delivery_log_lists_filters_and_shows_attempt_detail()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        using var receiver = new FakeWebhookReceiver();
        var hook = await CreateWebhookAsync(adminId, workspaceId, receiver.Url, Renamed);
        var other = await CreateWebhookAsync(adminId, workspaceId, receiver.Url, Renamed);
        for (var i = 0; i < 3; i++)
        {
            await using var ctx = As(adminId);
            await ctx.Sender.Send(new SendWebhookTestEventCommand(workspaceId, hook.Webhook.Id));
        }
        receiver.Respond = _ => new FakeResponse(500);
        await using (var ctx = As(adminId))
            await ctx.Sender.Send(new SendWebhookTestEventCommand(workspaceId, hook.Webhook.Id));
        await using (var ctx = As(adminId))
            await ctx.Sender.Send(new SendWebhookTestEventCommand(workspaceId, other.Webhook.Id));

        await using var query = As(adminId);
        var all = await query.Sender.Send(new GetWebhookDeliveriesQuery(workspaceId, hook.Webhook.Id));
        Assert.Equal(4, all.Value!.TotalCount);
        Assert.Equal("DeadLetter", all.Value.Items[0].Status); // newest first
        var page = await query.Sender.Send(new GetWebhookDeliveriesQuery(workspaceId, hook.Webhook.Id, null, 2, 3));
        Assert.Single(page.Value!.Items);
        var ok = await query.Sender.Send(new GetWebhookDeliveriesQuery(workspaceId, hook.Webhook.Id, WebhookDeliveryStatus.Succeeded));
        Assert.Equal(3, ok.Value!.TotalCount);
        var bad = await query.Sender.Send(new GetWebhookDeliveriesQuery(workspaceId, hook.Webhook.Id, null, 0, 20));
        Assert.Equal("Webhook.InvalidPage", bad.Error!.Code);

        var failedId = all.Value.Items[0].Id;
        var detail = await query.Sender.Send(new GetWebhookDeliveryQuery(workspaceId, hook.Webhook.Id, failedId));
        Assert.True(detail.IsSuccess, detail.Error?.Message);
        using (var payload = JsonDocument.Parse(detail.Value!.Payload))
            Assert.Equal("webhook.test", payload.RootElement.GetProperty("type").GetString());
        var attempt = Assert.Single(detail.Value.Attempts);
        Assert.Equal(500, attempt.StatusCode);
        Assert.Contains("receiver says no", attempt.ResponseSnippet);

        var foreign = await query.Sender.Send(new GetWebhookDeliveryQuery(workspaceId, other.Webhook.Id, failedId));
        Assert.Equal("Webhook.DeliveryNotFound", foreign.Error!.Code);
    }

    /// <summary>Finished deliveries older than the retention window are purged together with their attempts; recent and waiting ones stay.</summary>
    [Fact]
    public async Task Old_finished_deliveries_are_purged_but_recent_and_pending_ones_stay()
    {
        var (adminId, workspaceId) = await SeedAdminWorkspaceAsync();
        using var receiver = new FakeWebhookReceiver();
        var hook = await CreateWebhookAsync(adminId, workspaceId, receiver.Url, Renamed);
        var old = await SeedDeliveryAsync(hook.Webhook.Id, workspaceId, WebhookDeliveryStatus.Succeeded, completedAt: DateTimeOffset.UtcNow.AddDays(-40), withAttempt: true);
        var recent = await SeedDeliveryAsync(hook.Webhook.Id, workspaceId, WebhookDeliveryStatus.Succeeded, completedAt: DateTimeOffset.UtcNow.AddDays(-2));
        var pending = await SeedDeliveryAsync(hook.Webhook.Id, workspaceId, WebhookDeliveryStatus.Pending, completedAt: null);

        await using var ctx = AsAnon();
        var purged = await ctx.Get<IWebhookDeliveryProcessor>().PurgeOldAsync();

        Assert.True(purged >= 1);
        await using var db = SeedDb();
        Assert.False(await db.WebhookDeliveries.AnyAsync(d => d.Id == old));
        Assert.False(await db.WebhookDeliveryAttempts.AnyAsync(a => a.WebhookDeliveryId == old));
        Assert.True(await db.WebhookDeliveries.AnyAsync(d => d.Id == recent));
        Assert.True(await db.WebhookDeliveries.AnyAsync(d => d.Id == pending));
    }

    /// <summary>The dispatcher job exists as a seeded, enabled definition and Hangfire knows its key (otherwise it would never be scheduled).</summary>
    [Fact]
    public async Task The_dispatcher_job_definition_is_seeded()
    {
        await using var db = SeedDb();

        var definition = await db.JobDefinitions.SingleAsync(d => d.Key == "WebhookDeliveryDispatch");

        Assert.True(definition.IsEnabled);
        Assert.Equal("* * * * *", definition.CronExpression);
        Assert.Equal(Core.Domain.Jobs.JobDefinition.WebhookDeliveryDispatchId, definition.Id);
    }

    // ── helpers ───────────────────────────────────────────────────────────────

    private static bool Verify(string secret, ReceivedWebhook request) =>
        WebhookSignature.Verify(secret, request.Headers["X-Webhook-Timestamp"], request.Headers["X-Webhook-Signature"],
            Encoding.UTF8.GetBytes(request.Body), TimeSpan.FromMinutes(5), DateTimeOffset.UtcNow);

    private async Task<WebhookWithSecretResponse> CreateWebhookAsync(Guid adminId, Guid workspaceId, string url, IReadOnlyList<string> events)
    {
        await using var ctx = As(adminId);
        var result = await ctx.Sender.Send(new CreateWebhookCommand(workspaceId, $"hook-{Uid()}", url, events));
        Assert.True(result.IsSuccess, result.Error?.Message);
        return result.Value!;
    }

    private async Task ProcessAsync(Guid deliveryId)
    {
        await using var ctx = AsAnon();
        await ctx.Get<IWebhookDeliveryProcessor>().ProcessAsync(deliveryId);
    }

    private async Task<WebhookDelivery> GetDeliveryAsync(Guid id)
    {
        await using var db = SeedDb();
        return await db.WebhookDeliveries.AsNoTracking().SingleAsync(d => d.Id == id);
    }

    private async Task<List<WebhookDelivery>> DeliveriesAsync(Guid webhookId)
    {
        await using var db = SeedDb();
        return await db.WebhookDeliveries.AsNoTracking().Where(d => d.WebhookSubscriptionId == webhookId).ToListAsync();
    }

    private async Task<WebhookDelivery> SingleDeliveryAsync(Guid webhookId) => Assert.Single(await DeliveriesAsync(webhookId));

    private async Task MakeDueAsync(Guid deliveryId)
    {
        await using var db = SeedDb();
        await db.WebhookDeliveries.Where(d => d.Id == deliveryId).ExecuteUpdateAsync(d => d
            .SetProperty(x => x.NextAttemptAt, DateTimeOffset.UtcNow.AddSeconds(-1))
            .SetProperty(x => x.LockedUntil, (DateTimeOffset?)null));
    }

    private async Task<Guid> SeedDeliveryAsync(Guid webhookId, Guid workspaceId, WebhookDeliveryStatus status, DateTimeOffset? completedAt, bool withAttempt = false)
    {
        var id = Guid.NewGuid();
        await using var db = SeedDb();
        db.WebhookDeliveries.Add(new WebhookDelivery
        {
            Id = id, WebhookSubscriptionId = webhookId, WorkspaceId = workspaceId, EventId = Guid.NewGuid(),
            EventType = WebhookEventCatalog.Types.WorkspaceRenamed, Payload = "{}", Status = status,
            NextAttemptAt = status == WebhookDeliveryStatus.Pending ? DateTimeOffset.UtcNow.AddHours(1) : null,
            CreatedAt = completedAt ?? DateTimeOffset.UtcNow, CompletedAt = completedAt,
        });
        if (withAttempt)
            db.WebhookDeliveryAttempts.Add(new WebhookDeliveryAttempt { Id = Guid.NewGuid(), WebhookDeliveryId = id, AttemptNumber = 1, AttemptedAt = DateTimeOffset.UtcNow, DurationMs = 5, StatusCode = 200 });
        await db.SaveChangesAsync();
        return id;
    }

    private async Task<(Guid AdminId, Guid WorkspaceId)> SeedAdminWorkspaceAsync()
    {
        var workspaceId = Guid.NewGuid();
        var adminId = Guid.NewGuid();

        await using var db = SeedDb();
        db.Workspaces.Add(new Workspace { Id = workspaceId, Name = $"Workspace-{Uid()}" });
        db.Users.Add(new User
        {
            Id = adminId, Email = $"admin-{Uid()}@test.local", FirstName = "Admin",
            PasswordHash = "x", LastWorkspaceId = workspaceId, IsActive = true,
            Mfa = new MfaSettings { UserId = adminId }, Notifications = new NotificationSettings { UserId = adminId },
        });
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = adminId, WorkspaceId = workspaceId,
            RoleId = AdminRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return (adminId, workspaceId);
    }

    private async Task<Guid> SeedMemberAsync(Guid workspaceId)
    {
        var userId = Guid.NewGuid();
        await using var db = SeedDb();
        db.Users.Add(new User
        {
            Id = userId, Email = $"member-{Uid()}@test.local", FirstName = "Member",
            PasswordHash = "x", LastWorkspaceId = workspaceId, IsActive = true,
            Mfa = new MfaSettings { UserId = userId }, Notifications = new NotificationSettings { UserId = userId },
        });
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = userId, WorkspaceId = workspaceId,
            RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return userId;
    }

    private async Task<Guid> SeedPlatformAdminAsync()
    {
        var userId = Guid.NewGuid();
        var workspaceId = Guid.NewGuid();
        await using var db = SeedDb();
        db.Workspaces.Add(new Workspace { Id = workspaceId, Name = $"Platform-{Uid()}" });
        db.Users.Add(new User
        {
            Id = userId, Email = $"platform-{Uid()}@test.local", FirstName = "Platform",
            PasswordHash = "x", LastWorkspaceId = workspaceId, IsActive = true, IsPlatformAdmin = true,
            Mfa = new MfaSettings { UserId = userId }, Notifications = new NotificationSettings { UserId = userId },
        });
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = userId, WorkspaceId = workspaceId,
            RoleId = AdminRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return userId;
    }
}
