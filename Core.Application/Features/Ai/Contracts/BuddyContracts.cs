using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Ai.Contracts;

/// <summary>A suggested training partner with the AI's reason and the factors both share.</summary>
public sealed record BuddySuggestionDto(
    Guid Id,
    Guid UserId,
    string DisplayName,
    string? AvatarUrl,
    string? Goals,
    ExperienceLevel? ExperienceLevel,
    IReadOnlyList<PreferredTimeSlot> PreferredTimes,
    string Explanation,
    IReadOnlyList<string> SharedFactors);
