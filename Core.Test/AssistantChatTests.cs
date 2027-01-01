using Core.Application.Common;
using Core.Application.Common.Paging;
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

/// <summary>M11.4-B the assistant chat on the real database, with a fake embedding model and a fake chat model.</summary>
[Collection("Integration")]
public sealed class AssistantChatTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private async Task<Workspace> SeedGymAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"ac-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        await db.SaveChangesAsync();
        return gym;
    }

    private async Task<User> SeedMemberAsync(Guid gymId, string first = "Mia")
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"ac-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true,
            FirstName = first, LastName = "Test", LastWorkspaceId = gymId,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gymId, RoleId = GymRoles.MemberId, Status = MembershipStatus.Active,
            IsActive = true, JoinedAt = DateTimeOffset.UtcNow.AddDays(-1),
        });
        await db.SaveChangesAsync();
        return user;
    }

    /// <summary>One Indexed document with one chunk on a vector axis; returns the document id.</summary>
    private async Task<Guid> SeedDocumentAsync(Guid gymId, string title, string content, int axis, double cosine = 1)
    {
        var author = await SeedMemberAsync(gymId, "Staff");
        var document = new KnowledgeDocument
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, Title = title, SourceType = KnowledgeSource.Faq, Content = content,
            Language = "en", Status = KnowledgeStatus.Indexed, CreatedByUserId = author.Id,
        };
        await using var db = SeedDb();
        db.AddRange(document, new KnowledgeChunk
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, DocumentId = document.Id, Content = content, TokenCount = 10,
            Embedding = Mix(axis, cosine), EmbeddingModel = "fake-model",
        });
        await db.SaveChangesAsync();
        return document.Id;
    }

    /// <summary>A unit vector whose cosine with <see cref="FakeEmbeddingClient.Axis"/> of <paramref name="axis"/> is <paramref name="cosine"/>.</summary>
    private static float[] Mix(int axis, double cosine)
    {
        var vector = new float[KnowledgeChunk.EmbeddingDimensions];
        vector[axis] = (float)cosine;
        vector[100] = (float)Math.Sqrt(1 - cosine * cosine);
        return vector;
    }

    private async Task<Guid> NewConversationAsync(TestContext ctx)
    {
        var created = await ctx.Sender.Send(new CreateAssistantConversationCommand());
        Assert.True(created.IsSuccess, created.Error.Code);
        return created.Value!.Id;
    }

    private async Task<int> MessageCountAsync(Guid conversationId)
    {
        await using var db = SeedDb();
        return await db.AssistantMessages.IgnoreQueryFilters().CountAsync(m => m.ConversationId == conversationId);
    }

    /// <summary>The answer cites the retrieved source, which is stored with its document, snippet and score; usage is logged for both calls.</summary>
    [Fact]
    public async Task Answer_cites_the_retrieved_source_and_logs_usage()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var sauna = await SeedDocumentAsync(gym.Id, "Sauna hours", "The sauna is open from 07:00 to 22:00.", axis: 1);
        await SeedDocumentAsync(gym.Id, "Parking", "Parking is behind the hall.", axis: 2);

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        ctx.Get<FakeEmbeddingClient>().VectorFor = _ => FakeEmbeddingClient.Axis(1);
        ctx.Get<FakeChatModelClient>().Respond = (_, _) => ChatResponse.Text("The sauna is open from 07:00 to 22:00 [1].", 300, 30, 0.0004m);
        var conversation = await NewConversationAsync(ctx);

        var result = await ctx.Sender.Send(new SendAssistantMessageCommand(conversation, "When is the sauna open?"));

        Assert.True(result.IsSuccess, result.Error.Code);
        var answer = result.Value!.AssistantMessage;
        Assert.Equal(AssistantRole.Assistant, answer.Role);
        Assert.False(answer.CanEscalate);
        var citation = Assert.Single(answer.Citations);
        Assert.Equal((1, sauna, "Sauna hours"), (citation.Rank, citation.DocumentId, citation.Title));

        await using var db = SeedDb();
        var stored = await db.AssistantMessages.IgnoreQueryFilters().Where(m => m.ConversationId == conversation).OrderBy(m => m.CreatedAt).ToListAsync();
        Assert.Equal([AssistantMessageRole.User, AssistantMessageRole.Assistant], stored.Select(m => m.Role));
        Assert.Equal(result.Value.UserMessageId, stored[0].Id);
        Assert.Equal((300, 30, "fake-chat"), (stored[1].PromptTokens, stored[1].CompletionTokens, stored[1].Model));
        Assert.Equal(1m, stored[1].TopScore);

        var usage = await db.AiUsageLogs.IgnoreQueryFilters().Where(u => u.WorkspaceId == gym.Id).ToListAsync();
        var call = Assert.Single(usage, u => u.Feature == AiUsageFeature.Assistant);
        Assert.Equal((member.Id, 300, 30, 0.0004m, true), (call.UserId, call.PromptTokens, call.CompletionTokens, call.CostUsd, call.Success));
        Assert.Single(usage, u => u.Feature == AiUsageFeature.Embedding);
    }

    /// <summary>A citation number outside the retrieved set is removed from the text and never stored.</summary>
    [Fact]
    public async Task Citation_outside_the_retrieved_set_is_rejected()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        await SeedDocumentAsync(gym.Id, "Sauna hours", "The sauna is open from 07:00.", axis: 1);

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        ctx.Get<FakeEmbeddingClient>().VectorFor = _ => FakeEmbeddingClient.Axis(1);
        ctx.Get<FakeChatModelClient>().Respond = (_, _) => ChatResponse.Text("Open at seven [1]. Also free towels [7] and lockers [0] [99999999999].", 10, 5, 0);
        var conversation = await NewConversationAsync(ctx);

        var result = await ctx.Sender.Send(new SendAssistantMessageCommand(conversation, "When is the sauna open?"));

        var answer = result.Value!.AssistantMessage;
        Assert.Equal("Open at seven [1]. Also free towels and lockers .".Replace(" .", "."), answer.Content);
        Assert.Equal([1], answer.Citations.Select(c => c.Rank));
        await using var db = SeedDb();
        Assert.Single(await db.AssistantCitations.IgnoreQueryFilters().Where(c => c.WorkspaceId == gym.Id).ToListAsync());
    }

    /// <summary>No matching source: a fixed answer with no model call, and the member may send the question to staff.</summary>
    [Fact]
    public async Task No_matching_source_gives_a_fixed_answer_without_a_model_call()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        await SeedDocumentAsync(gym.Id, "Parking", "Parking is behind the hall.", axis: 2);

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        ctx.Get<FakeEmbeddingClient>().VectorFor = _ => FakeEmbeddingClient.Axis(5);
        var conversation = await NewConversationAsync(ctx);

        var result = await ctx.Sender.Send(new SendAssistantMessageCommand(conversation, "Do you sell protein bars?"));

        var answer = result.Value!.AssistantMessage;
        Assert.Equal(AssistantAnswering.NoSourcesAnswer, answer.Content);
        Assert.True(answer.CanEscalate);
        Assert.Empty(answer.Citations);
        Assert.Empty(ctx.Get<FakeChatModelClient>().Calls);
    }

    /// <summary>A weak match still reaches the model, but the answer is flagged as low confidence.</summary>
    [Fact]
    public async Task Weak_match_is_flagged_as_low_confidence()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        await SeedDocumentAsync(gym.Id, "Sauna hours", "The sauna is open from 07:00.", axis: 1, cosine: 0.3);

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        ctx.Get<FakeEmbeddingClient>().VectorFor = _ => FakeEmbeddingClient.Axis(1);
        var conversation = await NewConversationAsync(ctx);

        var result = await ctx.Sender.Send(new SendAssistantMessageCommand(conversation, "Is there a steam room?"));

        var answer = result.Value!.AssistantMessage;
        Assert.True(answer.CanEscalate);
        Assert.Single(answer.Citations);
        Assert.Single(ctx.Get<FakeChatModelClient>().Calls);
    }

    /// <summary>Only this gym's documents are ever shown to the model, even when another gym's chunk is closer.</summary>
    [Fact]
    public async Task Another_gyms_knowledge_is_never_used()
    {
        var gym = await SeedGymAsync();
        var other = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        await SeedDocumentAsync(gym.Id, "Mine", "Our lockers are free.", axis: 2);
        await SeedDocumentAsync(other.Id, "Theirs", "Their secret code is 1234.", axis: 1);

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        ctx.Get<FakeEmbeddingClient>().VectorFor = _ => FakeEmbeddingClient.Axis(1);
        var conversation = await NewConversationAsync(ctx);

        var result = await ctx.Sender.Send(new SendAssistantMessageCommand(conversation, "What is the code?"));

        Assert.Equal(AssistantAnswering.NoSourcesAnswer, result.Value!.AssistantMessage.Content);
        Assert.Empty(ctx.Get<FakeChatModelClient>().Calls);
    }

    /// <summary>A follow-up question is rewritten before the search; the first question is not.</summary>
    [Fact]
    public async Task Follow_up_is_rewritten_before_the_search()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        await SeedDocumentAsync(gym.Id, "Sauna hours", "The sauna is open from 07:00.", axis: 1);

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        var embeddings = ctx.Get<FakeEmbeddingClient>();
        embeddings.VectorFor = _ => FakeEmbeddingClient.Axis(1);
        var chat = ctx.Get<FakeChatModelClient>();
        var conversation = await NewConversationAsync(ctx);

        await ctx.Sender.Send(new SendAssistantMessageCommand(conversation, "When is the sauna open?"));
        Assert.Single(chat.Calls);
        Assert.Equal("When is the sauna open?", Assert.Single(embeddings.Calls[0]));

        chat.Respond = (_, call) => call == 2 ? ChatResponse.Text("When does the sauna close?", 10, 5, 0) : ChatResponse.Text("At night [1].", 10, 5, 0);
        await ctx.Sender.Send(new SendAssistantMessageCommand(conversation, "And when does it close?"));

        Assert.Equal(3, chat.Calls.Count);
        Assert.Equal("When does the sauna close?", Assert.Single(embeddings.Calls[1]));
        // The answer is still asked with the member's own words.
        Assert.Equal("And when does it close?", chat.Calls[2].Messages[^1].Content);
    }

    /// <summary>A provider that is down gives 503 and a refusal to answer gives 429; nothing is saved, the cost is logged.</summary>
    [Theory]
    [InlineData(ChatFailure.Unavailable, ErrorType.ServiceUnavailable, "Assistant.Unavailable")]
    [InlineData(ChatFailure.RateLimited, ErrorType.TooManyRequests, "Assistant.RateLimited")]
    public async Task Provider_failure_saves_nothing(ChatFailure failure, ErrorType type, string code)
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        await SeedDocumentAsync(gym.Id, "Sauna hours", "The sauna is open from 07:00.", axis: 1);

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        ctx.Get<FakeEmbeddingClient>().VectorFor = _ => FakeEmbeddingClient.Axis(1);
        ctx.Get<FakeChatModelClient>().Respond = (_, _) => ChatResponse.Failed("HTTP 500", failure);
        var conversation = await NewConversationAsync(ctx);

        var result = await ctx.Sender.Send(new SendAssistantMessageCommand(conversation, "When is the sauna open?"));

        Assert.False(result.IsSuccess);
        Assert.Equal((code, type), (result.Error.Code, result.Error.Type));
        Assert.Equal(0, await MessageCountAsync(conversation));
        await using var db = SeedDb();
        var logged = await db.AiUsageLogs.IgnoreQueryFilters().SingleAsync(u => u.WorkspaceId == gym.Id && u.Feature == AiUsageFeature.Assistant);
        Assert.False(logged.Success);
    }

    /// <summary>With no chat model set up the route answers 503 at once and calls nothing.</summary>
    [Fact]
    public async Task Without_a_chat_model_the_answer_is_503()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        var chat = ctx.Get<FakeChatModelClient>();
        chat.IsAvailable = false;
        var conversation = await NewConversationAsync(ctx);

        var result = await ctx.Sender.Send(new SendAssistantMessageCommand(conversation, "Hello?"));

        Assert.Equal(("Assistant.Unavailable", ErrorType.ServiceUnavailable), (result.Error.Code, result.Error.Type));
        Assert.Empty(chat.Calls);
        Assert.Empty(ctx.Get<FakeEmbeddingClient>().Calls);
    }

    /// <summary>A conversation is its member's own: another member's, another gym's and a missing id are the same 404.</summary>
    [Fact]
    public async Task Conversation_of_someone_else_is_not_found()
    {
        var gym = await SeedGymAsync();
        var owner = await SeedMemberAsync(gym.Id);
        var other = await SeedMemberAsync(gym.Id);
        Guid conversation;
        await using (var mine = As(owner.Id, owner.Email!, workspaceId: gym.Id))
            conversation = await NewConversationAsync(mine);

        await using var ctx = As(other.Id, other.Email!, workspaceId: gym.Id);
        Assert.Equal("Assistant.ConversationNotFound", (await ctx.Sender.Send(new GetAssistantConversationQuery(conversation))).Error.Code);
        Assert.Equal("Assistant.ConversationNotFound", (await ctx.Sender.Send(new GetAssistantMessagesQuery(conversation, null, null))).Error.Code);
        Assert.Equal("Assistant.ConversationNotFound", (await ctx.Sender.Send(new SendAssistantMessageCommand(conversation, "Hi"))).Error.Code);
        Assert.Equal("Assistant.ConversationNotFound", (await ctx.Sender.Send(new GetAssistantConversationQuery(Guid.NewGuid()))).Error.Code);
        Assert.Empty((await ctx.Sender.Send(new GetAssistantConversationsQuery(null, null))).Value!.Items);
    }

    /// <summary>Messages longer than 1000 characters and empty ones are refused before anything is called.</summary>
    [Fact]
    public async Task Message_length_is_validated()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        var conversation = await NewConversationAsync(ctx);

        var tooLong = await ctx.Sender.Send(new SendAssistantMessageCommand(conversation, new string('a', 1001)));
        var empty = await ctx.Sender.Send(new SendAssistantMessageCommand(conversation, "  "));

        Assert.Equal(ErrorType.Validation, tooLong.Error.Type);
        Assert.Equal(ErrorType.Validation, empty.Error.Type);
        Assert.Empty(ctx.Get<FakeChatModelClient>().Calls);
    }

    /// <summary>The first question names the conversation; lists and messages page by cursor, newest first.</summary>
    [Fact]
    public async Task Conversations_and_messages_page_by_cursor()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        await SeedDocumentAsync(gym.Id, "Sauna hours", "The sauna is open from 07:00.", axis: 1);

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        ctx.Get<FakeEmbeddingClient>().VectorFor = _ => FakeEmbeddingClient.Axis(1);
        var older = await NewConversationAsync(ctx);
        await ctx.Sender.Send(new SendAssistantMessageCommand(older, "When is the sauna open?"));
        var empty = await NewConversationAsync(ctx);
        await ctx.Sender.Send(new SendAssistantMessageCommand(older, "Thanks, and on Sundays?"));

        var page1 = (await ctx.Sender.Send(new GetAssistantConversationsQuery(null, 1))).Value!;
        // `older` had the latest message, so it is first even though `empty` was created after it.
        Assert.Equal(older, page1.Items[0].Id);
        Assert.Equal("When is the sauna open?", page1.Items[0].Title);
        Assert.StartsWith("Fake answer", page1.Items[0].LastMessagePreview);
        var page2 = (await ctx.Sender.Send(new GetAssistantConversationsQuery(page1.NextCursor, 1))).Value!;
        Assert.Equal(empty, Assert.Single(page2.Items).Id);
        Assert.Equal(AssistantConversationStatus.Open, page2.Items[0].Status);
        Assert.Null(page2.NextCursor);

        var messages = (await ctx.Sender.Send(new GetAssistantMessagesQuery(older, null, 3))).Value!;
        Assert.Equal([AssistantRole.Assistant, AssistantRole.User, AssistantRole.Assistant], messages.Items.Select(m => m.Role));
        Assert.NotNull(messages.NextCursor);
        var rest = (await ctx.Sender.Send(new GetAssistantMessagesQuery(older, messages.NextCursor, 3))).Value!;
        Assert.Equal([AssistantRole.User], rest.Items.Select(m => m.Role));
        Assert.Single(messages.Items[2].Citations);
        Assert.Null((await ctx.Sender.Send(new GetAssistantConversationQuery(older))).Value!.Escalation);
    }

    /// <summary>An off-topic question that shares only a stop word with the gym's documents gets the fixed answer and no model call.</summary>
    [Fact]
    public async Task Off_topic_question_sharing_a_stop_word_calls_no_model()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        await SeedDocumentAsync(gym.Id, "Parking", "Parking is behind the hall.", axis: 2);

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        ctx.Get<FakeEmbeddingClient>().VectorFor = _ => FakeEmbeddingClient.Axis(5);
        var conversation = await NewConversationAsync(ctx);

        var result = await ctx.Sender.Send(new SendAssistantMessageCommand(conversation, "What is the capital of France?"));

        Assert.Equal(AssistantAnswering.NoSourcesAnswer, result.Value!.AssistantMessage.Content);
        Assert.Empty(ctx.Get<FakeChatModelClient>().Calls);
    }

    /// <summary>
    /// A grounded answer stays grounded after its document is re-indexed (the old chunk and its citation are deleted): the stored
    /// score, not the citation count, says whether it can be escalated. An answer that cited nothing stays escalatable.
    /// </summary>
    [Fact]
    public async Task Escalation_flag_survives_re_indexing_of_the_source()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var document = await SeedDocumentAsync(gym.Id, "Sauna hours", "The sauna is open from 07:00.", axis: 1);

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        ctx.Get<FakeEmbeddingClient>().VectorFor = _ => FakeEmbeddingClient.Axis(1);
        var chat = ctx.Get<FakeChatModelClient>();
        var conversation = await NewConversationAsync(ctx);
        var grounded = (await ctx.Sender.Send(new SendAssistantMessageCommand(conversation, "When is the sauna open?"))).Value!.AssistantMessage;
        chat.Respond = (_, _) => ChatResponse.Text("I am not sure about that.", 10, 5, 0);
        var ungrounded = (await ctx.Sender.Send(new SendAssistantMessageCommand(conversation, "Is there a steam room?"))).Value!.AssistantMessage;
        Assert.False(grounded.CanEscalate);
        Assert.True(ungrounded.CanEscalate);

        await using (var db = SeedDb())
        {
            // What re-indexing does: the document's chunks go, and their citations with them.
            await db.KnowledgeChunks.IgnoreQueryFilters().Where(c => c.DocumentId == document).ExecuteDeleteAsync();
        }

        var messages = (await ctx.Sender.Send(new GetAssistantMessagesQuery(conversation, null, 10))).Value!.Items;
        Assert.False(messages.Single(m => m.Id == grounded.Id).CanEscalate);
        Assert.True(messages.Single(m => m.Id == ungrounded.Id).CanEscalate);
    }

    /// <summary>A cursor that is not one of ours is a 422 on both cursor routes, not a silent first page.</summary>
    [Fact]
    public async Task Bad_cursor_is_refused()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        var conversation = await NewConversationAsync(ctx);

        Assert.Equal(ErrorType.Validation, (await ctx.Sender.Send(new GetAssistantConversationsQuery("garbage", null))).Error.Type);
        Assert.Equal(ErrorType.Validation, (await ctx.Sender.Send(new GetAssistantMessagesQuery(conversation, "garbage", null))).Error.Type);
    }

    /// <summary>
    /// The right source is cited for at least 80% of 24 questions. The vectors are fake (a question and its document share an
    /// axis), so this checks the pipeline (search, fusion, citation check, storage), not the quality of a real embedding model.
    /// </summary>
    [Fact]
    public async Task Right_source_is_cited_for_most_of_24_questions()
    {
        var gym = await SeedGymAsync();
        var member = await SeedMemberAsync(gym.Id);
        var documents = new Dictionary<int, Guid>();
        for (var topic = 1; topic <= 8; topic++)
            documents[topic] = await SeedDocumentAsync(gym.Id, $"Topic {topic}", $"Information about topic{topic} of the gym.", axis: topic);

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        var embeddings = ctx.Get<FakeEmbeddingClient>();
        // The first source is the nearest, so a model that cites [1] cites the right document.
        ctx.Get<FakeChatModelClient>().Respond = (_, _) => ChatResponse.Text("Here is the answer [1].", 10, 5, 0);
        var right = 0;
        for (var i = 0; i < 24; i++)
        {
            var topic = i % 8 + 1;
            embeddings.VectorFor = _ => FakeEmbeddingClient.Axis(topic);
            // A new conversation per question: a follow-up would be rewritten first, which this test is not about.
            var conversation = await NewConversationAsync(ctx);
            var result = await ctx.Sender.Send(new SendAssistantMessageCommand(conversation, $"Question {i} about topic{topic}?"));
            if (result.Value!.AssistantMessage.Citations.FirstOrDefault()?.DocumentId == documents[topic])
                right++;
        }

        Assert.True(right >= 24 * 0.8, $"{right} of 24 questions cited the right source");
    }
}
