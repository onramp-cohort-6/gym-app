using System.Net;
using System.Net.Http.Headers;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Ai.Assistant;
using Core.Application.Features.Ai.Chat;
using Core.Application.Features.Ai.Contracts;
using Core.Domain.Ai;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Core.Test;

/// <summary>M11.5-B escalations: the member sends a question to staff, staff read the draft, answer or close, on the real database.</summary>
[Collection("Integration")]
public sealed class AssistantEscalationTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private async Task<Workspace> SeedGymAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"esc-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        await db.SaveChangesAsync();
        return gym;
    }

    private async Task<User> SeedMemberAsync(Guid gymId, string first = "Mia", Guid? roleId = null)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"esc-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true,
            FirstName = first, LastName = "Test", LastWorkspaceId = gymId,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gymId, RoleId = roleId ?? GymRoles.MemberId, Status = MembershipStatus.Active,
            IsActive = true, JoinedAt = DateTimeOffset.UtcNow.AddDays(-1),
        });
        await db.SaveChangesAsync();
        return user;
    }

    private async Task SeedDocumentAsync(Guid gymId, string title, string content, int axis, double cosine = 1)
    {
        var author = await SeedMemberAsync(gymId, "Staff");
        var document = new KnowledgeDocument
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, Title = title, SourceType = KnowledgeSource.Faq, Content = content,
            Language = "en", Status = KnowledgeStatus.Indexed, CreatedByUserId = author.Id,
        };
        var vector = new float[KnowledgeChunk.EmbeddingDimensions];
        vector[axis] = (float)cosine;
        vector[100] = (float)Math.Sqrt(1 - cosine * cosine);
        await using var db = SeedDb();
        db.AddRange(document, new KnowledgeChunk
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, DocumentId = document.Id, Content = content, TokenCount = 10,
            Embedding = vector, EmbeddingModel = "fake-model",
        });
        await db.SaveChangesAsync();
    }

    /// <summary>A conversation with one question the assistant could not answer; returns the conversation and the question message ids.</summary>
    private async Task<(Guid Conversation, Guid Question)> AskUnanswerableAsync(TestContext ctx)
    {
        ctx.Get<FakeEmbeddingClient>().VectorFor = _ => FakeEmbeddingClient.Axis(5);
        var created = await ctx.Sender.Send(new CreateAssistantConversationCommand());
        var asked = await ctx.Sender.Send(new SendAssistantMessageCommand(created.Value!.Id, "Do you sell protein bars?"));
        Assert.True(asked.IsSuccess, asked.Error.Code);
        return (created.Value.Id, asked.Value!.UserMessageId);
    }

    /// <summary>The acceptance path: an unanswerable question escalates as low confidence, has a draft for staff, and the member sees Open then Answered.</summary>
    [Fact]
    public async Task Unanswerable_question_escalates_and_the_member_sees_open_then_answered()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var staff = await SeedMemberAsync(gym.Id, "Sam", GymRoles.All.Single(r => r.Name == "Manager").Id);
        await SeedDocumentAsync(gym.Id, "Shop", "The shop sells water and towels.", axis: 1);

        await using var memberCtx = As(member.Id, member.Email!, workspaceId: gym.Id);
        var (conversation, question) = await AskUnanswerableAsync(memberCtx);
        memberCtx.Get<FakeEmbeddingClient>().VectorFor = _ => FakeEmbeddingClient.Axis(1);
        memberCtx.Get<FakeChatModelClient>().Respond = (_, _) => ChatResponse.Text("Hello! Our shop sells water and towels. [1][9]", 50, 20, 0.0002m);

        var created = await memberCtx.Sender.Send(new EscalateAssistantQuestionCommand(conversation, question));

        Assert.True(created.IsSuccess, created.Error.Code);
        Assert.Equal((EscalationStatus.Open, EscalationReason.LowConfidence), (created.Value!.Status, created.Value.Reason));
        var mine = (await memberCtx.Sender.Send(new GetAssistantConversationQuery(conversation))).Value!;
        Assert.Equal(AssistantConversationStatus.Escalated, mine.Status);
        Assert.Equal((created.Value.Id, EscalationStatus.Open, "Do you sell protein bars?"), (mine.Escalation!.Id, mine.Escalation.Status, mine.Escalation.Question));

        await using var staffCtx = As(staff.Id, staff.Email!, workspaceId: gym.Id);
        var detail = (await staffCtx.Sender.Send(new GetEscalationQuery(created.Value.Id))).Value!;
        // The draft has no citation markers, and the model call was logged.
        Assert.Equal("Hello! Our shop sells water and towels.", detail.DraftReply);
        Assert.Equal(member.Id, detail.Member.UserId);
        Assert.Equal("Mia Test", detail.Member.DisplayName);
        Assert.Equal(AssistantRole.User, detail.RecentMessages[0].Role);
        await using (var db = SeedDb())
            Assert.Equal(1, await db.AiUsageLogs.IgnoreQueryFilters().CountAsync(u => u.WorkspaceId == gym.Id && u.Feature == AiUsageFeature.Assistant && u.UserId == member.Id));

        var answered = await staffCtx.Sender.Send(new AnswerEscalationCommand(created.Value.Id, "We do not, but we sell water."));

        Assert.True(answered.IsSuccess, answered.Error.Code);
        Assert.Equal(EscalationStatus.Answered, answered.Value!.Status);
        var after = (await memberCtx.Sender.Send(new GetAssistantConversationQuery(conversation))).Value!;
        Assert.Equal((EscalationStatus.Answered, AssistantConversationStatus.Open), (after.Escalation!.Status, after.Status));
        Assert.NotNull(after.Escalation.AnsweredAt);
        var newest = (await memberCtx.Sender.Send(new GetAssistantMessagesQuery(conversation, null, 1))).Value!.Items.Single();
        Assert.Equal((answered.Value.AnswerMessageId, AssistantRole.Staff, "We do not, but we sell water."), (newest.Id, newest.Role, newest.Content));
        Assert.False(newest.CanEscalate);

        var notice = Assert.Single(staffCtx.Get<CapturingGymNotifier>().Sent);
        Assert.Equal([member.Id], notice.UserIds);
        Assert.Equal(("AssistantConversation", conversation), (notice.EntityType, notice.EntityId));
        var row = (await staffCtx.Sender.Send(new GetEscalationQuery(created.Value.Id))).Value!;
        Assert.Equal("Sam Test", row.AssignedToName);
    }

    /// <summary>A confident answer the member still sends to staff is a "user asked" escalation; a second open one is refused.</summary>
    [Fact]
    public async Task Confident_answer_is_user_asked_and_one_open_escalation_per_conversation()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        await SeedDocumentAsync(gym.Id, "Sauna hours", "The sauna is open from 07:00.", axis: 1);

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        ctx.Get<FakeEmbeddingClient>().VectorFor = _ => FakeEmbeddingClient.Axis(1);
        ctx.Get<FakeChatModelClient>().Respond = (_, _) => ChatResponse.Text("Open at seven [1].", 10, 5, 0);
        var conversation = (await ctx.Sender.Send(new CreateAssistantConversationCommand())).Value!.Id;
        var question = (await ctx.Sender.Send(new SendAssistantMessageCommand(conversation, "When is the sauna open?"))).Value!.UserMessageId;

        var first = await ctx.Sender.Send(new EscalateAssistantQuestionCommand(conversation, question));
        var second = await ctx.Sender.Send(new EscalateAssistantQuestionCommand(conversation, question));

        Assert.Equal(EscalationReason.UserAsked, first.Value!.Reason);
        Assert.Equal("Escalation.AlreadyOpen", second.Error.Code);
        await using var db = SeedDb();
        Assert.Equal(1, await db.EscalationRequests.IgnoreQueryFilters().CountAsync(e => e.ConversationId == conversation));
    }

    /// <summary>Only the member's own question of their own conversation can be escalated.</summary>
    [Fact]
    public async Task Only_own_question_of_own_conversation_can_be_escalated()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var other = await SeedMemberAsync(gym.Id, "Omar");

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        var (conversation, question) = await AskUnanswerableAsync(ctx);
        var answerId = (await ctx.Sender.Send(new GetAssistantMessagesQuery(conversation, null, 5))).Value!.Items.First(m => m.Role == AssistantRole.Assistant).Id;

        Assert.Equal("Escalation.QuestionNotFound", (await ctx.Sender.Send(new EscalateAssistantQuestionCommand(conversation, answerId))).Error.Code);
        Assert.Equal("Escalation.QuestionNotFound", (await ctx.Sender.Send(new EscalateAssistantQuestionCommand(conversation, Guid.NewGuid()))).Error.Code);

        await using var otherCtx = As(other.Id, other.Email!, workspaceId: gym.Id);
        Assert.Equal("Assistant.ConversationNotFound", (await otherCtx.Sender.Send(new EscalateAssistantQuestionCommand(conversation, question))).Error.Code);
    }

    /// <summary>A model that is down costs only the draft: the escalation is still saved.</summary>
    [Fact]
    public async Task Failing_model_leaves_the_escalation_without_a_draft()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var staff = await SeedMemberAsync(gym.Id, "Sam");

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        var (conversation, question) = await AskUnanswerableAsync(ctx);
        ctx.Get<FakeChatModelClient>().Respond = (_, _) => new ChatResponse(null, [], 0, 0, 0, "down", ChatFailure.Unavailable);

        var created = await ctx.Sender.Send(new EscalateAssistantQuestionCommand(conversation, question));

        Assert.True(created.IsSuccess, created.Error.Code);
        await using var staffCtx = As(staff.Id, staff.Email!, workspaceId: gym.Id);
        Assert.Null((await staffCtx.Sender.Send(new GetEscalationQuery(created.Value!.Id))).Value!.DraftReply);
    }

    /// <summary>Close keeps the answer out, reopens the conversation, and leaves nothing to answer afterwards (and the other way round).</summary>
    [Fact]
    public async Task Close_and_answer_exclude_each_other()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var staff = await SeedMemberAsync(gym.Id, "Sam");

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        var (conversation, question) = await AskUnanswerableAsync(ctx);
        var id = (await ctx.Sender.Send(new EscalateAssistantQuestionCommand(conversation, question))).Value!.Id;

        await using var staffCtx = As(staff.Id, staff.Email!, workspaceId: gym.Id);
        var closed = await staffCtx.Sender.Send(new CloseEscalationCommand(id, "Duplicate question"));
        Assert.Equal(EscalationStatus.Closed, closed.Value!.Status);
        Assert.Equal("Escalation.NotOpen", (await staffCtx.Sender.Send(new AnswerEscalationCommand(id, "Too late"))).Error.Code);
        Assert.Equal("Escalation.NotOpen", (await staffCtx.Sender.Send(new CloseEscalationCommand(id, null))).Error.Code);
        Assert.Empty(staffCtx.Get<CapturingGymNotifier>().Sent);

        var mine = (await ctx.Sender.Send(new GetAssistantConversationQuery(conversation))).Value!;
        Assert.Equal((AssistantConversationStatus.Open, EscalationStatus.Closed), (mine.Status, mine.Escalation!.Status));
        // The member may ask staff again once the first one is done.
        Assert.True((await ctx.Sender.Send(new EscalateAssistantQuestionCommand(conversation, question))).IsSuccess);

        await using var db = SeedDb();
        Assert.Equal(0, await db.AssistantMessages.IgnoreQueryFilters().CountAsync(m => m.ConversationId == conversation && m.Role == AssistantMessageRole.Staff));
        Assert.Contains(await db.ActivityLogs.Where(a => a.EntityType == "Escalation" && a.EntityId == id).Select(a => a.Action).ToListAsync(), a => a == "Closed");
    }

    /// <summary>The list filters by status, puts open ones first, pages, and never shows another gym's escalation.</summary>
    [Fact]
    public async Task List_filters_orders_and_stays_in_the_gym()
    {
        var gym = await SeedGymAsync();
        var other = await SeedGymAsync();
        var staff = await SeedMemberAsync(gym.Id, "Sam");
        var ids = new List<Guid>();
        foreach (var g in new[] { gym, gym, gym, other })
        {
            var member = await SeedMemberAsync(g.Id);
            await using var ctx = As(member.Id, member.Email!, workspaceId: g.Id);
            var (conversation, question) = await AskUnanswerableAsync(ctx);
            ids.Add((await ctx.Sender.Send(new EscalateAssistantQuestionCommand(conversation, question))).Value!.Id);
        }

        await using var staffCtx = As(staff.Id, staff.Email!, workspaceId: gym.Id);
        await staffCtx.Sender.Send(new CloseEscalationCommand(ids[0], null));

        var all = (await staffCtx.Sender.Send(new GetEscalationsQuery(1, 50, null))).Value!;
        Assert.Equal(3, all.TotalCount);
        Assert.Equal([EscalationStatus.Open, EscalationStatus.Open, EscalationStatus.Closed], all.Items.Select(i => i.Status));
        Assert.DoesNotContain(all.Items, i => i.Id == ids[3]);
        var open = (await staffCtx.Sender.Send(new GetEscalationsQuery(1, 1, EscalationStatus.Open))).Value!;
        Assert.Equal((2, 1, 2), (open.TotalCount, open.Items.Count, open.TotalPages));
        Assert.Equal("Escalation.NotFound", (await staffCtx.Sender.Send(new GetEscalationQuery(ids[3]))).Error.Code);
        Assert.Equal("Escalation.NotFound", (await staffCtx.Sender.Send(new AnswerEscalationCommand(ids[3], "x"))).Error.Code);
        Assert.Equal("Escalation.NotFound", (await staffCtx.Sender.Send(new CloseEscalationCommand(ids[3], null))).Error.Code);
    }

    /// <summary>A failing notifier never undoes a saved answer.</summary>
    [Fact]
    public async Task Failing_notifier_does_not_undo_the_answer()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var staff = await SeedMemberAsync(gym.Id, "Sam");
        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        var (conversation, question) = await AskUnanswerableAsync(ctx);
        var id = (await ctx.Sender.Send(new EscalateAssistantQuestionCommand(conversation, question))).Value!.Id;

        await using var staffCtx = As(staff.Id, staff.Email!, workspaceId: gym.Id);
        staffCtx.Get<CapturingGymNotifier>().FailWith = new InvalidOperationException("push down");

        Assert.True((await staffCtx.Sender.Send(new AnswerEscalationCommand(id, "We will check."))).IsSuccess);
    }

    /// <summary>Staff routes need knowledge.manage (Manager yes, Coach and Member no) through the real pipeline.</summary>
    [Theory]
    [InlineData("Manager", HttpStatusCode.OK)]
    [InlineData("Coach", HttpStatusCode.Forbidden)]
    [InlineData("Member", HttpStatusCode.Forbidden)]
    public async Task Staff_routes_need_knowledge_manage(string roleName, HttpStatusCode expected)
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);
        var gym = await SeedGymAsync();
        var user = await SeedMemberAsync(gym.Id, "Http", GymRoles.All.Single(r => r.Name == roleName).Id);
        await using var ctx = AsAnon();
        var loaded = await ctx.Get<IUserRepository>().GetByIdWithRoleAsync(user.Id) ?? throw new InvalidOperationException("seeded user missing");
        var token = (await ctx.Get<ITokenIssuanceService>().IssueAsync(loaded, gym.Id)).AccessToken;

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/assistant/escalations");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await api.Client.SendAsync(request);

        Assert.Equal(expected, response.StatusCode);
    }
}
