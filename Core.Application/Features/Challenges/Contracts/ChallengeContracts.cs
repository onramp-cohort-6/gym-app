using System.Text.Json.Serialization;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Challenges.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<ChallengeStatus>))]
public enum ChallengeStatus { Draft, Active, Ended }

/// <summary>What a challenge counts. Fixed to <see cref="CheckIns"/> in V1.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ChallengeMetric>))]
public enum ChallengeMetric { CheckIns }

public sealed record ChallengeRewardDto(int Rank, int BonusPoints);

public sealed record ChallengeListItemDto(Guid Id, string Title, string? CoverUrl, DateTimeOffset StartsAt, DateTimeOffset EndsAt, ChallengeStatus Status, int ParticipantCount, bool Joined);

public sealed record ChallengeDto(
    Guid Id, string Title, string Description, Guid? CoverMediaAssetId, string? CoverUrl, ChallengeMetric Metric, DateTimeOffset StartsAt,
    DateTimeOffset EndsAt, ChallengeStatus Status, int ParticipantCount, bool Joined, IReadOnlyList<ChallengeRewardDto> Rewards, int? MyScore, int? MyRank);

public sealed record ChallengeParticipationDto(Guid ChallengeId, bool Joined, DateTimeOffset? JoinedAt);

public sealed record ChallengeStandingDto(int Rank, MemberRef Member, int CheckIns);

public sealed record CreateChallengeRequest(string Title, string Description, DateTimeOffset StartsAt, DateTimeOffset EndsAt, Guid? CoverMediaAssetId, IReadOnlyList<ChallengeRewardDto> Rewards);

public sealed record UpdateChallengeRequest(string Title, string Description, DateTimeOffset StartsAt, DateTimeOffset EndsAt, Guid? CoverMediaAssetId, IReadOnlyList<ChallengeRewardDto> Rewards);
