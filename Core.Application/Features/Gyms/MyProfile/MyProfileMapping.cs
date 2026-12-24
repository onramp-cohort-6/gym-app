using System.Globalization;
using System.Text.Json;
using Core.Application.Common.GymTime;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Points;
using ExperienceLevel = Core.Application.Features.Gyms.Contracts.ExperienceLevel;
using StoredExperienceLevel = Core.Domain.Gyms.ExperienceLevel;

namespace Core.Application.Features.Gyms.MyProfile;

/// <summary>Turns the stored user and member profile into the contract shapes, and back.</summary>
internal static class MyProfileMapping
{
    // M10.0-B (#152) adds the two columns. Until then both switches read as on (the ER default) and are not saved.
    private const bool PushEnabled = true;
    private const bool InAppEnabled = true;

    private const string WebsiteDateFormat = "yyyy-MM-dd";

    private static readonly JsonSerializerOptions SlotJson = new(JsonSerializerDefaults.Web);

    private sealed record StoredSlot(DayOfWeek Day, string From, string To);

    public static MyProfileDto ToDto(User user, MemberProfile? profile)
    {
        var firstName = user.FirstName ?? string.Empty;
        var lastName = user.LastName ?? string.Empty;
        var displayName = $"{firstName} {lastName}".Trim();

        return new MyProfileDto(
            user.Id,
            firstName,
            lastName,
            displayName.Length > 0 ? displayName : user.Username ?? string.Empty,
            user.ProfilePicUrl,
            user.Username,
            profile?.MemberNumber,
            profile?.Bio,
            profile?.Goals,
            profile?.ExperienceLevel is { } level ? Enum.Parse<ExperienceLevel>(level.ToString()) : null,
            ReadSlots(profile?.PreferredTimes),
            ReadDateOfBirth(user.DateOfBirth),
            user.Gender,
            // MemberPoints does not exist yet (M4.0-B), so every member has 0 points: the first level.
            PointsCatalog.Levels[0].Name,
            profile?.LookingForPartner ?? false,
            profile?.ShowOnLeaderboard ?? true,
            PushEnabled,
            InAppEnabled);
    }

    public static PreferencesDto ToPreferences(MemberProfile profile)
        => new(profile.LookingForPartner, profile.ShowOnLeaderboard, PushEnabled, InAppEnabled);

    public static StoredExperienceLevel? ToStored(ExperienceLevel? level)
        => level is { } value ? Enum.Parse<StoredExperienceLevel>(value.ToString()) : null;

    /// <summary><c>User.DateOfBirth</c> is text: <c>ddMMyyyy</c>, or <c>yyyy-MM-dd</c> from the website's account page.</summary>
    public static DateOnly? ReadDateOfBirth(string? stored)
    {
        if (GymFormats.TryParseDate(stored, out var date))
            return date;

        return DateOnly.TryParseExact(stored, WebsiteDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date)
            ? date
            : null;
    }

    public static string? WriteSlots(IReadOnlyList<PreferredTimeSlot>? slots)
        => slots is not { Count: > 0 }
            ? null
            : JsonSerializer.Serialize(
                slots.Select(s => new StoredSlot(s.Day, GymFormats.FormatTime(s.From), GymFormats.FormatTime(s.To))), SlotJson);

    private static List<PreferredTimeSlot> ReadSlots(string? stored)
    {
        var slots = new List<PreferredTimeSlot>();
        if (string.IsNullOrWhiteSpace(stored))
            return slots;

        foreach (var slot in JsonSerializer.Deserialize<List<StoredSlot>>(stored, SlotJson) ?? [])
        {
            if (GymFormats.TryParseTime(slot.From, out var from) && GymFormats.TryParseTime(slot.To, out var to))
                slots.Add(new PreferredTimeSlot(slot.Day, from, to));
        }

        return slots;
    }
}
