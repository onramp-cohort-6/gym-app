using System.Diagnostics;
using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Ai.Contracts;
using Core.Application.Features.Ai.Knowledge;
using Core.Application.Features.Chat;
using Core.Application.Features.Gyms.MyProfile;
using Core.Domain.Ai;
using Core.Domain.Gyms;
using Contract = Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Ai.Buddy.Queries.GetBuddySuggestions;

/// <summary>
/// Every step reads the session gym only: the candidates, the vectors and the two profiles handed to the explainer all come from
/// queries that carry the gym filter. SQL picks and ranks the candidates (who is free, who is not already a partner or asked, the
/// vector similarity), the language model only writes the reason, and a model that is missing or fails never stops a suggestion:
/// it gets a text built from the shared factors.
/// </summary>
public sealed class GetBuddySuggestionsQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IGymRepository gymRepository,
    IBuddyRepository buddyRepository,
    IEmbeddingClient embeddings,
    IBuddyExplainer explainer,
    ILogger<GetBuddySuggestionsQueryHandler> logger) : IRequestHandler<GetBuddySuggestionsQuery, Result<ListResponse<BuddySuggestionDto>>>
{
    public async Task<Result<ListResponse<BuddySuggestionDto>>> Handle(GetBuddySuggestionsQuery request, CancellationToken cancellationToken)
    {
        var access = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!access.IsSuccess)
            return Result<ListResponse<BuddySuggestionDto>>.Failure(access.Error);
        var membership = access.Value!;
        var gymId = membership.WorkspaceId;
        var me = membership.UserId;
        var now = DateTimeOffset.UtcNow;

        var settings = await gymRepository.GetSettingsAsync(gymId, cancellationToken);
        var waitDays = settings?.DeclineWaitDays ?? GymSettings.DefaultDeclineWaitDays;
        var declinedAfter = now.AddDays(-waitDays);

        var current = await buddyRepository.ListCurrentAsync(gymId, me, now, declinedAfter, cancellationToken);
        if (current.Count == 0)
        {
            // False: a parallel request saved its own set first; either way the saved set is what is read back.
            await GenerateAsync(gymId, me, now, declinedAfter, cancellationToken);
            current = await buddyRepository.ListCurrentAsync(gymId, me, now, declinedAfter, cancellationToken);
        }

        var fresh = current.Where(c => c.Status == BuddySuggestionStatus.New).Select(c => c.Id).ToList();
        if (fresh.Count > 0)
            await buddyRepository.MarkViewedAsync(fresh, cancellationToken);

        return Result<ListResponse<BuddySuggestionDto>>.Success(new ListResponse<BuddySuggestionDto>(current.Select(ToDto).ToList()));
    }

    private async Task GenerateAsync(Guid gymId, Guid me, DateTimeOffset now, DateTimeOffset declinedAfter, CancellationToken ct)
    {
        var own = await buddyRepository.GetOwnProfileAsync(gymId, me, ct);
        if (own is null)
            return;

        var candidates = await buddyRepository.ListCandidatesAsync(
            gymId, me, now, declinedAfter, BuddyMatching.CandidatePool, ct);

        var myProfile = ToProfile(own);
        var fresh = await EmbedMissingAsync(gymId, me, [own, .. candidates], ct);

        IReadOnlyDictionary<Guid, double> similarities = new Dictionary<Guid, double>();
        if (fresh.Contains(me))
        {
            var withVector = candidates.Where(c => fresh.Contains(c.UserId)).Select(c => c.UserId).ToList();
            if (withVector.Count > 0)
                similarities = await buddyRepository.GetSimilaritiesAsync(gymId, me, withVector, ct);
        }

        var ranked = candidates
            .Select(c =>
            {
                var score = BuddyMatching.Score(myProfile, ToProfile(c), similarities.TryGetValue(c.UserId, out var s) ? s : null);
                return (Candidate: c, Score: score);
            })
            .Where(x => x.Score.Factors.Count > 0)
            .OrderByDescending(x => x.Score.Score).ThenBy(x => x.Candidate.UserId)
            .Take(BuddyMatching.MaxSuggestions)
            .ToList();

        var myPerson = ToPerson(own);
        // The model calls run side by side; the usage rows are written one at a time, as they share one context.
        var calls = await Task.WhenAll(ranked.Select(x =>
            CallExplainerAsync(myPerson, ToPerson(x.Candidate), x.Score.Factors, ct)));
        var explanations = new List<(string Text, string? TraceId)>();
        for (var i = 0; i < ranked.Count; i++)
            explanations.Add(await FinishExplanationAsync(gymId, me, ToPerson(ranked[i].Candidate), ranked[i].Score.Factors, calls[i], ct));

        var suggestions = ranked.Select((x, i) => new BuddySuggestion
        {
            Id = Guid.NewGuid(),
            WorkspaceId = gymId,
            UserId = me,
            SuggestedUserId = x.Candidate.UserId,
            Score = (decimal)x.Score.Score,
            Explanation = explanations[i].Text,
            SharedFactors = JsonSerializer.Serialize(x.Score.Factors),
            Status = BuddySuggestionStatus.New,
            TraceId = explanations[i].TraceId,
            ExpiresAt = now.AddDays(BuddyMatching.LifetimeDays),
        }).ToList();

        await buddyRepository.TryReplaceCurrentAsync(gymId, me, suggestions, ct);
    }

    /// <summary>Embeds the profiles whose stored vector is missing or of another text or model; returns the users that have a current one.</summary>
    private async Task<HashSet<Guid>> EmbedMissingAsync(Guid gymId, Guid me, IReadOnlyList<BuddyProfileRow> rows, CancellationToken ct)
    {
        var current = new HashSet<Guid>();
        var pending = new List<(Guid UserId, string Text, string Hash)>();
        foreach (var row in rows)
        {
            var text = BuddyMatching.ProfileText(ToProfile(row));
            if (text is null)
                continue;
            var hash = BuddyMatching.ProfileHash(embeddings.Model, text);
            if (row.VectorHash == hash)
                current.Add(row.UserId);
            else
                pending.Add((row.UserId, text, hash));
        }

        foreach (var batch in pending.Chunk(BuddyMatching.EmbedBatchSize))
        {
            var watch = Stopwatch.StartNew();
            var response = await embeddings.EmbedAsync(batch.Select(b => b.Text).ToList(), ct);
            var latency = (int)watch.ElapsedMilliseconds;

            // The money is spent once the provider answered, so the row is written even if the caller gave up.
            await buddyRepository.AddUsageAsync(new AiUsageLog
            {
                Id = Guid.NewGuid(),
                WorkspaceId = gymId,
                UserId = me,
                Feature = AiUsageFeature.Embedding,
                Model = embeddings.Model,
                PromptTokens = response.PromptTokens,
                CostUsd = response.CostUsd,
                LatencyMs = latency,
                Success = response.Vectors is not null,
                CreatedAt = DateTimeOffset.UtcNow,
            }, CancellationToken.None);

            if (response.Vectors is null || response.Vectors.Count != batch.Length)
            {
                // No vectors this time: the members still get matched on times and level.
                logger.LogWarning("Profile embedding failed for gym {WorkspaceId}: {Error}", gymId, response.Error);
                break;
            }

            var now = DateTimeOffset.UtcNow;
            for (var i = 0; i < batch.Length; i++)
            {
                await buddyRepository.UpsertVectorAsync(gymId, batch[i].UserId, response.Vectors[i], batch[i].Hash, now, ct);
                current.Add(batch[i].UserId);
            }
        }

        return current;
    }

    private sealed record ExplainerCall(BuddyExplanationResponse? Response, int LatencyMs);

    private async Task<ExplainerCall> CallExplainerAsync(
        BuddyPerson member, BuddyPerson buddy, IReadOnlyList<string> factors, CancellationToken ct)
    {
        if (!explainer.IsAvailable)
            return new ExplainerCall(null, 0);

        var watch = Stopwatch.StartNew();
        try
        {
            return new ExplainerCall(await explainer.ExplainAsync(new BuddyExplainRequest(member, buddy, factors), ct), (int)watch.ElapsedMilliseconds);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new ExplainerCall(BuddyExplanationResponse.Failed(ex.GetType().Name), (int)watch.ElapsedMilliseconds);
        }
    }

    private async Task<(string Text, string? TraceId)> FinishExplanationAsync(
        Guid gymId, Guid me, BuddyPerson buddy, IReadOnlyList<string> factors, ExplainerCall call, CancellationToken ct)
    {
        var fallback = Clip(BuddyMatching.FallbackExplanation(buddy.Name, factors));
        if (call.Response is not { } response)
            return (fallback, null);

        var text = string.IsNullOrWhiteSpace(response.Text) ? null : response.Text.Trim();
        await buddyRepository.AddUsageAsync(new AiUsageLog
        {
            Id = Guid.NewGuid(),
            WorkspaceId = gymId,
            UserId = me,
            Feature = AiUsageFeature.Buddy,
            Model = explainer.Model,
            PromptTokens = response.PromptTokens,
            CompletionTokens = response.CompletionTokens,
            CostUsd = response.CostUsd,
            LatencyMs = call.LatencyMs,
            Success = text is not null,
            TraceId = response.TraceId,
            CreatedAt = DateTimeOffset.UtcNow,
        }, CancellationToken.None);

        if (text is null)
        {
            logger.LogWarning("Buddy explanation failed for gym {WorkspaceId}: {Error}", gymId, response.Error);
            return (fallback, response.TraceId);
        }

        return (Clip(text), response.TraceId);
    }

    private static string Clip(string text)
        => text.Length <= BuddySuggestion.ExplanationMaxLength ? text : text[..(BuddySuggestion.ExplanationMaxLength - 1)] + "…";

    private static BuddyProfile ToProfile(BuddyProfileRow row)
        => new(row.Goals, row.Level, PartnerMapping.Slots(row.PreferredTimes));

    private static BuddyPerson ToPerson(BuddyProfileRow row)
    {
        var slots = PartnerMapping.Slots(row.PreferredTimes);
        return new BuddyPerson(
            PartnerMapping.DisplayName(row.FirstName, row.LastName, row.Username), row.Goals, row.Level?.ToString(),
            slots.Count == 0 ? null : BuddyMatching.TimesText(slots));
    }

    private static BuddySuggestionDto ToDto(BuddySuggestionRow row)
        => new(
            row.Id, row.SuggestedUserId, PartnerMapping.DisplayName(row.FirstName, row.LastName, row.Username), row.AvatarUrl, row.Goals,
            row.Level is { } level ? Enum.Parse<Contract.ExperienceLevel>(level.ToString()) : null,
            PartnerMapping.Slots(row.PreferredTimes), row.Explanation,
            JsonSerializer.Deserialize<List<string>>(row.SharedFactors) ?? []);
}
