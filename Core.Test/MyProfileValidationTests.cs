using Core.Application.Features.Gyms;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Gyms.MyProfile.UpdateMyMemberProfile;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Xunit;
using ExperienceLevel = Core.Application.Features.Gyms.Contracts.ExperienceLevel;

namespace Core.Test;

/// <summary>The rules of <c>PUT /me/profile</c> and the shape of a member invite code. No database needed.</summary>
public sealed class MyProfileValidationTests
{
    private static readonly UpdateMyMemberProfileCommandValidator Validator = new();

    private static readonly PreferredTimeSlot Morning = new(DayOfWeek.Monday, new TimeOnly(7, 0), new TimeOnly(8, 0));

    private static UpdateMyMemberProfileCommand Valid() => new(
        "Sam", "Stone", "Bio", "Goals", ExperienceLevel.Beginner, [Morning], new DateOnly(1990, 5, 1), Gender.Female);

    /// <summary>A full request and one with only the two required names both pass.</summary>
    [Fact]
    public void Full_and_minimal_requests_are_valid()
    {
        Assert.True(Validator.Validate(Valid()).IsValid);
        Assert.True(Validator.Validate(new UpdateMyMemberProfileCommand("Sam", "Stone", null, null, null, null, null, null)).IsValid);
    }

    /// <summary>A missing name or an oversized text is refused on that field.</summary>
    [Fact]
    public void Names_and_texts_are_limited()
    {
        AssertInvalid(Valid() with { FirstName = "  " }, "FirstName");
        AssertInvalid(Valid() with { LastName = new string('a', 101) }, "LastName");
        AssertInvalid(Valid() with { Bio = new string('a', 2001) }, "Bio");
        AssertInvalid(Valid() with { Goals = new string('a', 2001) }, "Goals");
    }

    /// <summary>Unknown enum values are refused.</summary>
    [Fact]
    public void Unknown_enum_values_are_refused()
    {
        AssertInvalid(Valid() with { ExperienceLevel = (ExperienceLevel)9 }, "ExperienceLevel");
        AssertInvalid(Valid() with { Gender = (Gender)9 }, "Gender");
    }

    /// <summary>A date of birth in the future or before 1900 is refused.</summary>
    [Fact]
    public void Date_of_birth_must_be_plausible()
    {
        AssertInvalid(Valid() with { DateOfBirth = DateOnly.FromDateTime(DateTimeOffset.UtcNow.UtcDateTime).AddDays(3) }, "DateOfBirth");
        AssertInvalid(Valid() with { DateOfBirth = new DateOnly(1899, 12, 31) }, "DateOfBirth");
    }

    /// <summary>Preferred times need start before end, no duplicates and at most 21 entries.</summary>
    [Fact]
    public void Preferred_times_are_checked()
    {
        AssertInvalid(Valid() with { PreferredTimes = [Morning with { To = Morning.From }] }, "PreferredTimes");
        AssertInvalid(Valid() with { PreferredTimes = [Morning, Morning] }, "PreferredTimes");
        AssertInvalid(Valid() with { PreferredTimes = [null!] }, "PreferredTimes");
        AssertInvalid(
            Valid() with { PreferredTimes = [.. Enumerable.Range(0, 22).Select(i => Morning with { To = new TimeOnly(8, i) })] },
            "PreferredTimes");
    }

    /// <summary>An invite code is 10 characters of the gym code alphabet, so it never matches an 8 character gym code.</summary>
    [Fact]
    public void Invite_codes_are_ten_unambiguous_characters()
    {
        var code = JoinCodes.GenerateInviteCode();

        Assert.Equal(MemberProfile.InviteCodeLength, code.Length);
        Assert.NotEqual(JoinCodes.Length, code.Length);
        Assert.DoesNotContain(code, c => "0O1IL".Contains(c) || !char.IsAsciiLetterOrDigit(c));
    }

    private static void AssertInvalid(UpdateMyMemberProfileCommand command, string property)
        => Assert.Contains(Validator.Validate(command).Errors, e => e.PropertyName == property);
}
