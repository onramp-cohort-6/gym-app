using System.Security.Cryptography;
using System.Text;
using Core.Domain.Gyms;
using Contract = Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Ai.Buddy;

/// <summary>A member's profile as buddy matching reads it.</summary>
public sealed record BuddyProfile(
    string? Goals, ExperienceLevel? Level, IReadOnlyList<Contract.PreferredTimeSlot> Slots);

/// <summary>The score of one candidate and the factors behind it (never empty for a candidate that qualifies).</summary>
public sealed record BuddyScore(double Score, IReadOnlyList<string> Factors);

/// <summary>
/// The matching rules, with no database. The vector similarity comes from SQL; this adds the preferred times and the
/// level, and names what the two share so the explanation can only talk about real overlaps.
/// </summary>
public static class BuddyMatching
{
    /// <summary>Suggestions per member.</summary>
    public const int MaxSuggestions = 5;

    /// <summary>Members read for one run (newest first), so a big gym costs a bounded number of embeddings.</summary>
    public const int CandidatePool = 200;

    /// <summary>Texts per embedding call.</summary>
    public const int EmbedBatchSize = 64;

    public const int LifetimeDays = 7;

    /// <summary>Cosine similarity at or above which two goal texts count as alike. Tune against real vectors.</summary>
    public const double SimilarGoalsThreshold = 0.6;

    public const double SimilarityWeight = 0.5;
    public const double TimeWeight = 0.3;
    public const double LevelWeight = 0.2;

    /// <summary>Weights when no vector exists for one of the two members.</summary>
    public const double TimeWeightWithoutVector = 0.6;
    public const double LevelWeightWithoutVector = 0.4;

    /// <summary>The text that is embedded, or null when the member wrote nothing to embed.</summary>
    public static string? ProfileText(BuddyProfile profile)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(profile.Goals))
            parts.Add($"Goals: {profile.Goals.Trim()}");
        if (profile.Level is { } level)
            parts.Add($"Experience level: {level}");
        if (profile.Slots.Count > 0)
            parts.Add($"Preferred times: {TimesText(profile.Slots)}");
        return parts.Count == 0 ? null : string.Join('\n', parts);
    }

    /// <summary>Hash of the model and the text; the vector is embedded again only when it differs.</summary>
    public static string ProfileHash(string model, string text)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(model + "\n" + text))).ToLowerInvariant();

    public static string TimesText(IReadOnlyList<Contract.PreferredTimeSlot> slots)
        => string.Join(", ", slots.Select(s => $"{s.Day.ToString()[..3]} {s.From:HH\\:mm}-{s.To:HH\\:mm}"));

    /// <summary>Overlap of the two weekly schedules as a share of the smaller one, 0 to 1; 0 when either has no times.</summary>
    public static double TimeOverlap(IReadOnlyList<Contract.PreferredTimeSlot> a, IReadOnlyList<Contract.PreferredTimeSlot> b)
    {
        var totalA = a.Sum(Minutes);
        var totalB = b.Sum(Minutes);
        if (totalA == 0 || totalB == 0)
            return 0;

        var overlap = 0;
        foreach (var x in a)
            foreach (var y in b.Where(y => y.Day == x.Day))
                overlap += OverlapMinutes(x, y);

        return Math.Min(1.0, (double)overlap / Math.Min(totalA, totalB));
    }

    /// <summary>1 for the same level, 0.5 for the next one, otherwise (or when either is unset) 0.</summary>
    public static double LevelCloseness(ExperienceLevel? a, ExperienceLevel? b)
    {
        if (a is not { } x || b is not { } y)
            return 0;
        return Math.Abs((int)x - (int)y) switch { 0 => 1, 1 => 0.5, _ => 0 };
    }

    /// <summary>Scores one candidate. <paramref name="similarity"/> is null when a vector is missing for either member.</summary>
    public static BuddyScore Score(BuddyProfile me, BuddyProfile other, double? similarity)
    {
        var time = TimeOverlap(me.Slots, other.Slots);
        var level = LevelCloseness(me.Level, other.Level);
        double? sim = similarity is { } s ? Math.Clamp(s, 0, 1) : null;

        var score = sim is { } v
            ? SimilarityWeight * v + TimeWeight * time + LevelWeight * level
            : TimeWeightWithoutVector * time + LevelWeightWithoutVector * level;

        var factors = new List<string>();
        if (sim >= SimilarGoalsThreshold)
            factors.Add("Similar goals");
        if (level == 1 && me.Level is { } shared)
            factors.Add($"Both {shared}");
        if (time > 0)
            factors.Add($"Both free on {string.Join(", ", SharedDays(me.Slots, other.Slots))}");

        return new BuddyScore(Math.Round(score, 4), factors);
    }

    /// <summary>The text used when no model wrote one: the shared factors in a sentence.</summary>
    public static string FallbackExplanation(string buddyName, IReadOnlyList<string> factors)
        => $"You and {buddyName} look like a good match: {string.Join("; ", factors.Select(f => char.ToLowerInvariant(f[0]) + f[1..]))}.";

    private static List<string> SharedDays(IReadOnlyList<Contract.PreferredTimeSlot> a, IReadOnlyList<Contract.PreferredTimeSlot> b)
        => a.Where(x => b.Any(y => y.Day == x.Day && OverlapMinutes(x, y) > 0))
            .Select(x => x.Day).Distinct().OrderBy(d => ((int)d + 6) % 7).Select(d => d.ToString()[..3]).ToList();

    private static int Minutes(Contract.PreferredTimeSlot s) => Math.Max(0, (int)(s.To.ToTimeSpan() - s.From.ToTimeSpan()).TotalMinutes);

    // TimeOnly subtraction wraps around midnight, so the minutes are taken from TimeSpans.
    private static int OverlapMinutes(Contract.PreferredTimeSlot x, Contract.PreferredTimeSlot y)
    {
        if (x.Day != y.Day)
            return 0;
        var start = x.From > y.From ? x.From : y.From;
        var end = x.To < y.To ? x.To : y.To;
        return Math.Max(0, (int)(end.ToTimeSpan() - start.ToTimeSpan()).TotalMinutes);
    }
}
