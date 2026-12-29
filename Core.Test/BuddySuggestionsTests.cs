using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Core.Application.Features.Ai.Buddy.Commands.DismissBuddySuggestion;
using Core.Application.Features.Ai.Buddy.Queries.GetBuddySuggestions;
using Core.Application.Features.Ai.Contracts;
using Core.Application.Common.Features;
using Core.Domain.Ai;
using Core.Domain.Chat;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>M11.7-B buddy suggestions on the real database with a fake embedding model and a fake chat model.</summary>
[Collection("Integration")]
public sealed class BuddySuggestionsTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private async Task<Workspace> SeedGymAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"bs-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        await db.SaveChangesAsync();
        return gym;
    }

    private async Task<User> SeedMemberAsync(
        Guid gymId, string first, string? goals = null, ExperienceLevel? level = null, string? times = null,
        bool looking = true, MembershipStatus status = MembershipStatus.Active, int joinedHoursAgo = 1)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"bs-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true,
            FirstName = first, LastName = "Test", LastWorkspaceId = gymId,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        var membership = new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gymId, RoleId = GymRoles.MemberId, Status = status,
            IsActive = status == MembershipStatus.Active, JoinedAt = DateTimeOffset.UtcNow.AddHours(-joinedHoursAgo),
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(membership);
        db.MemberProfiles.Add(new MemberProfile
        {
            WorkspaceMembershipId = membership.Id, WorkspaceId = gymId, LookingForPartner = looking, Goals = goals,
            ExperienceLevel = level, PreferredTimes = times,
        });
        await db.SaveChangesAsync();
        return user;
    }

    private static string Slots(string from, string to, int day = 1) => JsonSerializer.Serialize(
        new[] { new { day, from, to } }, new JsonSerializerOptions(JsonSerializerDefaults.Web));

    /// <summary>Goals that mention "strength" sit on one vector axis and "yoga" on another, so equal topics are alike and others unrelated.</summary>
    private static float[] VectorFor(string text) =>
        FakeEmbeddingClient.Axis(text.Contains("strength", StringComparison.OrdinalIgnoreCase) ? 1 : text.Contains("yoga", StringComparison.OrdinalIgnoreCase) ? 2 : 3);

    private async Task<(Application.Common.Result<Application.Common.Paging.ListResponse<BuddySuggestionDto>> Result, FakeEmbeddingClient Embeddings, FakeBuddyExplainer Explainer)>
        GetAsync(User me, Guid gymId, Action<FakeEmbeddingClient, FakeBuddyExplainer>? arrange = null)
    {
        await using var ctx = As(me.Id, me.Email!, workspaceId: gymId);
        var embeddings = ctx.Get<FakeEmbeddingClient>();
        var explainer = ctx.Get<FakeBuddyExplainer>();
        embeddings.VectorFor = VectorFor;
        arrange?.Invoke(embeddings, explainer);
        var result = await ctx.Sender.Send(new GetBuddySuggestionsQuery());
        return (result, embeddings, explainer);
    }

    private async Task<IReadOnlyList<BuddySuggestionDto>> ItemsAsync(User me, Guid gymId, Action<FakeEmbeddingClient, FakeBuddyExplainer>? arrange = null)
    {
        var (result, _, _) = await GetAsync(me, gymId, arrange);
        Assert.True(result.IsSuccess, result.Error.Code);
        return result.Value!.Items;
    }

    /// <summary>Only active members of this gym who look for a partner are suggested: not me, not a member who is off, pending, in another gym, already a partner or already asked.</summary>
    [Fact]
    public async Task Suggests_only_eligible_members_of_my_gym()
    {
        var gym = await SeedGymAsync();
        var otherGym = await SeedGymAsync();
        var times = Slots("06:00", "08:00");
        var me = await SeedMemberAsync(gym.Id, "Me", "build strength", ExperienceLevel.Intermediate, times);
        var good = await SeedMemberAsync(gym.Id, "Good", "strength training", ExperienceLevel.Intermediate, times);
        await SeedMemberAsync(gym.Id, "Off", "strength", ExperienceLevel.Intermediate, times, looking: false);
        await SeedMemberAsync(gym.Id, "Waiting", "strength", ExperienceLevel.Intermediate, times, status: MembershipStatus.Pending);
        await SeedMemberAsync(otherGym.Id, "Elsewhere", "strength", ExperienceLevel.Intermediate, times);
        var partner = await SeedMemberAsync(gym.Id, "Partner", "strength", ExperienceLevel.Intermediate, times);
        var asked = await SeedMemberAsync(gym.Id, "Asked", "strength", ExperienceLevel.Intermediate, times);

        var (a, b) = Partnership.OrderedPair(me.Id, partner.Id);
        await using (var db = SeedDb())
        {
            // A partnership needs its request and its chat to exist.
            var accepted = new TrainTogetherRequest
            {
                Id = Guid.NewGuid(), WorkspaceId = gym.Id, RequesterUserId = a, TargetUserId = b,
                Status = TrainTogetherStatus.Accepted, ExpiresAt = DateTimeOffset.UtcNow.AddDays(3),
            };
            var chat = new Conversation { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Type = ConversationType.Direct, DirectKey = Conversation.DirectKeyFor(a, b) };
            db.AddRange(accepted, chat);
            await db.SaveChangesAsync();
            db.Partnerships.Add(new Partnership
            {
                Id = Guid.NewGuid(), WorkspaceId = gym.Id, RequestId = accepted.Id, UserAId = a, UserBId = b,
                ConversationId = chat.Id, StartedAt = DateTimeOffset.UtcNow,
            });
            db.TrainTogetherRequests.Add(new TrainTogetherRequest
            {
                Id = Guid.NewGuid(), WorkspaceId = gym.Id, RequesterUserId = me.Id, TargetUserId = asked.Id,
                Status = TrainTogetherStatus.Pending, ExpiresAt = DateTimeOffset.UtcNow.AddDays(3),
            });
            await db.SaveChangesAsync();
        }

        var items = await ItemsAsync(me, gym.Id);

        var item = Assert.Single(items);
        Assert.Equal(good.Id, item.UserId);
        Assert.Equal("Good Test", item.DisplayName);
        Assert.Contains("Similar goals", item.SharedFactors);
        Assert.Contains("Both Intermediate", item.SharedFactors);
        Assert.Contains("Both free on Mon", item.SharedFactors);
    }

    /// <summary>The model is given both profiles (so the reason can use them) and nothing from another gym; the call is logged as Buddy usage.</summary>
    [Fact]
    public async Task Explanation_is_written_from_both_profiles_and_no_other_gym_data()
    {
        var gym = await SeedGymAsync();
        var otherGym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me", "build strength", ExperienceLevel.Beginner, Slots("06:00", "08:00"));
        var good = await SeedMemberAsync(gym.Id, "Good", "strength and mobility", ExperienceLevel.Beginner, Slots("07:00", "09:00"));
        await SeedMemberAsync(otherGym.Id, "Secret", "strength secret-goal-elsewhere", ExperienceLevel.Beginner, Slots("06:00", "08:00"));

        var (result, _, explainer) = await GetAsync(me, gym.Id);

        Assert.True(result.IsSuccess, result.Error.Code);
        var item = Assert.Single(result.Value!.Items);
        Assert.Equal(good.Id, item.UserId);
        Assert.Contains("build strength", item.Explanation);
        Assert.Contains("strength and mobility", item.Explanation);

        var call = Assert.Single(explainer.Calls);
        Assert.Equal(("Me Test", "build strength", "Beginner"), (call.Member.Name, call.Member.Goals, call.Member.Level));
        Assert.Equal(("Good Test", "strength and mobility"), (call.Buddy.Name, call.Buddy.Goals));
        Assert.DoesNotContain(explainer.Calls, c => c.Buddy.Goals?.Contains("secret-goal-elsewhere") == true);

        await using var db = SeedDb();
        var usage = await db.AiUsageLogs.IgnoreQueryFilters().Where(u => u.WorkspaceId == gym.Id && u.UserId == me.Id).ToListAsync();
        Assert.Contains(usage, u => u.Feature == AiUsageFeature.Buddy && u.Success && u.TraceId == "trace-1");
        Assert.Contains(usage, u => u.Feature == AiUsageFeature.Embedding && u.Success);
        Assert.Empty(await db.AiUsageLogs.IgnoreQueryFilters().Where(u => u.WorkspaceId == otherGym.Id).ToListAsync());
    }

    /// <summary>The closer goal ranks first; the member with nothing in common but the same level and day follows, and a candidate with no overlap at all is left out.</summary>
    [Fact]
    public async Task Ranks_by_vector_similarity_times_and_level()
    {
        var gym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me", "build strength", ExperienceLevel.Beginner, Slots("06:00", "08:00"));
        var similar = await SeedMemberAsync(gym.Id, "Similar", "strength", ExperienceLevel.Advanced, Slots("18:00", "19:00"));
        var overlap = await SeedMemberAsync(gym.Id, "Overlap", "yoga", ExperienceLevel.Intermediate, Slots("06:00", "08:00"));
        await SeedMemberAsync(gym.Id, "Nothing", "yoga", ExperienceLevel.Advanced, Slots("18:00", "19:00"));

        var items = await ItemsAsync(me, gym.Id);

        // Similar: 0.5 * 1; Overlap: 0.3 * 1 + 0.2 * 0.5; Nothing: no factor.
        Assert.Equal([similar.Id, overlap.Id], items.Select(i => i.UserId).ToArray());
    }

    /// <summary>The second read returns the saved suggestions with no new model call, and they are marked Viewed.</summary>
    [Fact]
    public async Task Suggestions_are_kept_between_reads()
    {
        var gym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me", "strength", ExperienceLevel.Beginner);
        await SeedMemberAsync(gym.Id, "Other", "strength", ExperienceLevel.Beginner);

        var first = await ItemsAsync(me, gym.Id);
        var (secondResult, embeddings, explainer) = await GetAsync(me, gym.Id);

        Assert.Equal(first.Select(i => i.Id), secondResult.Value!.Items.Select(i => i.Id));
        Assert.Empty(embeddings.Calls);
        Assert.Empty(explainer.Calls);
        await using var db = SeedDb();
        Assert.All(await db.BuddySuggestions.IgnoreQueryFilters().Where(s => s.UserId == me.Id).ToListAsync(), s => Assert.Equal(BuddySuggestionStatus.Viewed, s.Status));
    }

    /// <summary>A profile is embedded once: another member's read reuses the vectors, and only a changed profile is embedded again.</summary>
    [Fact]
    public async Task Vectors_are_reused_until_the_profile_changes()
    {
        var gym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me", "strength", ExperienceLevel.Beginner);
        var other = await SeedMemberAsync(gym.Id, "Other", "strength", ExperienceLevel.Beginner);

        var (_, firstEmbeddings, _) = await GetAsync(me, gym.Id);
        Assert.Equal(2, firstEmbeddings.Calls.Sum(c => c.Count));

        // Other reads for themselves: both vectors exist already.
        var (_, secondEmbeddings, _) = await GetAsync(other, gym.Id);
        Assert.Empty(secondEmbeddings.Calls);

        await using (var db = SeedDb())
        {
            var membership = await db.WorkspaceMemberships.IgnoreQueryFilters().SingleAsync(m => m.UserId == other.Id && m.WorkspaceId == gym.Id);
            await db.MemberProfiles.IgnoreQueryFilters().Where(p => p.WorkspaceMembershipId == membership.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Goals, "strength and speed"));
            await db.BuddySuggestions.IgnoreQueryFilters().Where(s => s.UserId == me.Id).ExecuteDeleteAsync();
        }

        var (_, thirdEmbeddings, _) = await GetAsync(me, gym.Id);
        var texts = thirdEmbeddings.Calls.SelectMany(c => c).ToList();
        Assert.Equal(1, texts.Count);
        Assert.Contains("strength and speed", texts[0]);
    }

    /// <summary>When the chat model fails or is not set up, the suggestion still has a reason built from the shared factors.</summary>
    [Fact]
    public async Task A_missing_or_failing_chat_model_falls_back_to_a_factor_text()
    {
        var gym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me", "strength", ExperienceLevel.Beginner);
        await SeedMemberAsync(gym.Id, "Other", "strength", ExperienceLevel.Beginner);

        var failing = await ItemsAsync(me, gym.Id, (_, explainer) => explainer.FailOnCall = 1);
        Assert.Equal("You and Other Test look like a good match: similar goals; both Beginner.", Assert.Single(failing).Explanation);

        await using (var db = SeedDb())
        {
            Assert.Contains(await db.AiUsageLogs.IgnoreQueryFilters().Where(u => u.UserId == me.Id && u.Feature == AiUsageFeature.Buddy).ToListAsync(), u => !u.Success);
            await db.BuddySuggestions.IgnoreQueryFilters().Where(s => s.UserId == me.Id).ExecuteDeleteAsync();
        }

        var (result, _, explainer) = await GetAsync(me, gym.Id, (_, e) => e.IsAvailable = false);
        Assert.Empty(explainer.Calls);
        Assert.StartsWith("You and Other Test look like a good match", Assert.Single(result.Value!.Items).Explanation);
    }

    /// <summary>If the embedding model fails, members are still matched on times and level, and "Similar goals" is not claimed.</summary>
    [Fact]
    public async Task A_failing_embedding_model_still_matches_on_times_and_level()
    {
        var gym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me", "strength", ExperienceLevel.Beginner);
        await SeedMemberAsync(gym.Id, "Other", "strength", ExperienceLevel.Beginner);

        var items = await ItemsAsync(me, gym.Id, (embeddings, _) => embeddings.FailOnCall = 1);

        var item = Assert.Single(items);
        Assert.Equal(["Both Beginner"], item.SharedFactors);
    }

    /// <summary>A dismissed suggestion is hidden for good: it is not in the list, not made again, and dismissing twice is fine; another member's suggestion is a 404.</summary>
    [Fact]
    public async Task Dismiss_hides_the_suggestion_for_good_and_only_for_its_owner()
    {
        var gym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me", "strength", ExperienceLevel.Beginner);
        var other = await SeedMemberAsync(gym.Id, "Other", "strength", ExperienceLevel.Beginner);
        var stranger = await SeedMemberAsync(gym.Id, "Stranger", "yoga", ExperienceLevel.Advanced);
        var id = Assert.Single(await ItemsAsync(me, gym.Id)).Id;

        await using (var ctx = As(stranger.Id, stranger.Email!, workspaceId: gym.Id))
        {
            var refused = await ctx.Sender.Send(new DismissBuddySuggestionCommand(id));
            Assert.Equal("Buddy.NotFound", refused.Error.Code);
        }

        await using (var ctx = As(me.Id, me.Email!, workspaceId: gym.Id))
        {
            Assert.True((await ctx.Sender.Send(new DismissBuddySuggestionCommand(id))).IsSuccess);
            Assert.True((await ctx.Sender.Send(new DismissBuddySuggestionCommand(id))).IsSuccess);
            Assert.Equal("Buddy.NotFound", (await ctx.Sender.Send(new DismissBuddySuggestionCommand(Guid.NewGuid()))).Error.Code);
        }

        // Nothing is made again for the dismissed person, even after a regeneration.
        Assert.DoesNotContain(await ItemsAsync(me, gym.Id), i => i.UserId == other.Id);
        await using var db = SeedDb();
        Assert.Equal(BuddySuggestionStatus.Dismissed, (await db.BuddySuggestions.IgnoreQueryFilters().SingleAsync(s => s.Id == id)).Status);
    }

    /// <summary>Expired suggestions are replaced by a new run.</summary>
    [Fact]
    public async Task Expired_suggestions_are_made_again()
    {
        var gym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me", "strength", ExperienceLevel.Beginner);
        await SeedMemberAsync(gym.Id, "Other", "strength", ExperienceLevel.Beginner);
        var old = Assert.Single(await ItemsAsync(me, gym.Id)).Id;

        await using (var db = SeedDb())
            await db.BuddySuggestions.IgnoreQueryFilters().ExecuteUpdateAsync(s => s.SetProperty(x => x.ExpiresAt, DateTimeOffset.UtcNow.AddMinutes(-1)));

        var again = Assert.Single(await ItemsAsync(me, gym.Id));

        Assert.NotEqual(old, again.Id);
        await using var check = SeedDb();
        Assert.Single(await check.BuddySuggestions.IgnoreQueryFilters().Where(s => s.UserId == me.Id).ToListAsync());
    }

    /// <summary>A member who switches partner search off between two reads disappears from the saved suggestions at once, not after a week.</summary>
    [Fact]
    public async Task A_member_who_switches_partner_search_off_is_no_longer_suggested()
    {
        var gym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me", "strength", ExperienceLevel.Beginner);
        var other = await SeedMemberAsync(gym.Id, "Other", "strength", ExperienceLevel.Beginner);
        Assert.Equal(other.Id, Assert.Single(await ItemsAsync(me, gym.Id)).UserId);

        await using (var db = SeedDb())
            await db.MemberProfiles.IgnoreQueryFilters().Where(p => p.WorkspaceId == gym.Id && p.WorkspaceMembership.UserId == other.Id)
                .ExecuteUpdateAsync(p => p.SetProperty(x => x.LookingForPartner, false));

        Assert.DoesNotContain(await ItemsAsync(me, gym.Id), i => i.UserId == other.Id);
    }

    /// <summary>A person who declined my request inside the decline wait is not suggested from the saved rows, and is suggested again once the wait is over.</summary>
    [Fact]
    public async Task A_person_who_declined_me_is_hidden_during_the_decline_wait()
    {
        var gym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me", "strength", ExperienceLevel.Beginner);
        var other = await SeedMemberAsync(gym.Id, "Other", "strength", ExperienceLevel.Beginner);
        Assert.Equal(other.Id, Assert.Single(await ItemsAsync(me, gym.Id)).UserId);

        var declined = new TrainTogetherRequest
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, RequesterUserId = me.Id, TargetUserId = other.Id,
            Status = TrainTogetherStatus.Declined, ExpiresAt = DateTimeOffset.UtcNow.AddDays(3), RespondedAt = DateTimeOffset.UtcNow.AddHours(-1),
        };
        await using (var db = SeedDb())
        {
            db.TrainTogetherRequests.Add(declined);
            await db.SaveChangesAsync();
        }

        Assert.DoesNotContain(await ItemsAsync(me, gym.Id), i => i.UserId == other.Id);

        await using (var db = SeedDb())
            await db.TrainTogetherRequests.IgnoreQueryFilters().Where(r => r.Id == declined.Id)
                .ExecuteUpdateAsync(r => r.SetProperty(x => x.RespondedAt, DateTimeOffset.UtcNow.AddDays(-(GymSettings.DefaultDeclineWaitDays + 1))));

        Assert.Contains(await ItemsAsync(me, gym.Id), i => i.UserId == other.Id);
    }

    /// <summary>With the gym.ai.buddyMatching switch off the route is refused, and a person with no membership in the gym is refused (401).</summary>
    [Fact]
    public async Task Feature_off_and_non_members_are_refused()
    {
        var gym = await SeedGymAsync();
        var me = await SeedMemberAsync(gym.Id, "Me", "strength", ExperienceLevel.Beginner);
        var outsider = await SeedMemberAsync((await SeedGymAsync()).Id, "Outsider", "strength");

        var (notMember, _, _) = await GetAsync(outsider, gym.Id);
        Assert.Equal("Auth.WorkspaceAccessRevoked", notMember.Error.Code);

        await SetPlatformFeatureAsync(FeatureRegistry.Keys.GymAiBuddyMatching, false);
        try
        {
            var (off, _, _) = await GetAsync(me, gym.Id);
            Assert.Equal("Feature.Disabled", off.Error.Code);
        }
        finally
        {
            await ResetFeatureSwitchesAsync();
        }
    }
}
