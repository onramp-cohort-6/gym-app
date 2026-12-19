using System.Text.Json.Serialization;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Chat.Contracts;

/// <summary>Where the caller stands with a member in partner search. Waiting means a decline wait is running.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<RequestState>))]
public enum RequestState
{
    None,
    Sent,
    Received,
    Waiting,
}

/// <summary>State of a train-together request (ER: <c>TrainTogetherRequests.Status</c>).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<PartnerRequestStatus>))]
public enum PartnerRequestStatus
{
    Pending,
    Accepted,
    Declined,
    Expired,
    Cancelled,
}

/// <summary>Which requests <c>GET /partner-requests</c> lists.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<PartnerRequestDirection>))]
public enum PartnerRequestDirection
{
    Incoming,
    Outgoing,
}

/// <summary>State of a partnership (ER: <c>Partnerships.Status</c>).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<PartnershipStatus>))]
public enum PartnershipStatus
{
    Active,
    Ended,
}

/// <summary>One member in partner search. CanRequestFrom is set while a decline wait is running.</summary>
public sealed record PartnerSearchRowDto(
    Guid UserId,
    string DisplayName,
    string? AvatarUrl,
    string? Goals,
    ExperienceLevel? ExperienceLevel,
    IReadOnlyList<PreferredTimeSlot> PreferredTimes,
    RequestState RequestState,
    DateTimeOffset? CanRequestFrom);

/// <summary>Body of <c>POST /partner-requests</c>. SuggestedTime is one proposed date and time (UTC, like booking times); null means "my own preferred times".</summary>
public sealed record CreatePartnerRequest(Guid TargetUserId, DateTimeOffset? SuggestedTime, string? Message);

/// <summary>A new request and when it expires.</summary>
public sealed record PartnerRequestCreatedDto(Guid Id, PartnerRequestStatus Status, DateTimeOffset ExpiresAt);

/// <summary>One request; UserId is the other member (the sender for incoming, the target for outgoing).</summary>
public sealed record PartnerRequestDto(
    Guid Id,
    Guid UserId,
    string DisplayName,
    string? AvatarUrl,
    string? Message,
    DateTimeOffset? SuggestedTime,
    PartnerRequestStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    DateTimeOffset? CanRequestFrom);

/// <summary>The partnership and partner chat an accepted request created.</summary>
public sealed record PartnerRequestAcceptedDto(Guid PartnershipId, Guid ConversationId);

/// <summary>A request after decline or cancel.</summary>
public sealed record PartnerRequestStateDto(Guid Id, PartnerRequestStatus Status);

/// <summary>One of the caller's partnerships and its chat.</summary>
public sealed record PartnershipDto(Guid Id, MemberRef Partner, PartnershipStatus Status, DateTimeOffset StartedAt, DateTimeOffset? EndedAt, Guid ConversationId);

/// <summary>An ended partnership; its chat becomes read-only.</summary>
public sealed record PartnershipEndedDto(Guid Id, PartnershipStatus Status, DateTimeOffset EndedAt);
