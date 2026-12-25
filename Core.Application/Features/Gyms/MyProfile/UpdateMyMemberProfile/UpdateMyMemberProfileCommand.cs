using Core.Application.Common.Cqrs;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Identity;
using ExperienceLevel = Core.Application.Features.Gyms.Contracts.ExperienceLevel;

namespace Core.Application.Features.Gyms.MyProfile.UpdateMyMemberProfile;

/// <summary>
/// Replaces the caller's profile (<c>PUT /me/profile</c>): an empty optional field clears it. Name, date of birth and
/// gender belong to the user and so change in every gym; the rest belongs to the session gym.
/// </summary>
public sealed record UpdateMyMemberProfileCommand(
    string FirstName,
    string LastName,
    string? Bio,
    string? Goals,
    ExperienceLevel? ExperienceLevel,
    IReadOnlyList<PreferredTimeSlot>? PreferredTimes,
    DateOnly? DateOfBirth,
    Gender? Gender) : ICommand<MyProfileDto>;
