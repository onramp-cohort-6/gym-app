using Core.Application.Features.Gyms.Contracts;

namespace Core.Api.Stubs.Samples;

/// <summary>A person of the sample gym. <see cref="Ref"/> is how other screens show them.</summary>
public sealed record SampleMember(Guid UserId, string FirstName, string LastName, string? MemberNumber, string RoleName)
{
    public string DisplayName => $"{FirstName} {LastName}";
    public string AvatarUrl => $"https://cdn.example.com/avatars/{UserId:N}.webp";
    public MemberRef Ref => new(UserId, DisplayName, AvatarUrl);
}

/// <summary>
/// The one sample gym every stub uses, with stable ids so a list id works on the detail route.
/// Labels are placeholders until the owners check them against the Stitch screens.
/// </summary>
public static class GymSamples
{
    public static readonly Guid GymId = Guid.Parse("6a1d0000-0000-4000-8000-000000000001");
    public const string GymName = "Iron Cedar Gym";
    public const string Address = "112 Hamra Street, Beirut";
    public const string Phone = "+961 1 345 678";
    public const string Description = "Strength, classes and a friendly community in the heart of Hamra.";
    public const string LogoUrl = "https://cdn.example.com/gyms/iron-cedar/logo.webp";
    public const string Currency = "USD";
    public const string TimeZone = "Asia/Beirut";
    public const decimal Latitude = 33.8959m;
    public const decimal Longitude = 35.4828m;

    /// <summary>"Now" of the samples (UTC), so relative dates stay plausible.</summary>
    public static readonly DateTimeOffset Now = new(2026, 12, 17, 9, 0, 0, TimeSpan.Zero);

    public static readonly DateOnly Today = new(2026, 12, 17);

    public static readonly SampleMember Maya = new(Guid.Parse("6a1d0001-0000-4000-8000-000000000001"), "Maya", "Fares", null, "Front desk");
    public static readonly SampleMember Hadi = new(Guid.Parse("6a1d0001-0000-4000-8000-000000000002"), "Hadi", "Rahme", null, "Coach");
    public static readonly SampleMember Layla = new(Guid.Parse("6a1d0001-0000-4000-8000-000000000003"), "Layla", "Haddad", "M-0101", "Member");
    public static readonly SampleMember Omar = new(Guid.Parse("6a1d0001-0000-4000-8000-000000000004"), "Omar", "Khalil", "M-0102", "Member");
    public static readonly SampleMember Sara = new(Guid.Parse("6a1d0001-0000-4000-8000-000000000005"), "Sara", "Mansour", "M-0103", "Member");
    public static readonly SampleMember Karim = new(Guid.Parse("6a1d0001-0000-4000-8000-000000000006"), "Karim", "Nassar", "M-0104", "Member");
    public static readonly SampleMember Nour = new(Guid.Parse("6a1d0001-0000-4000-8000-000000000007"), "نور", "الأمين", "M-0105", "Member");
    public static readonly SampleMember Rami = new(Guid.Parse("6a1d0001-0000-4000-8000-000000000008"), "رامي", "صعب", "M-0106", "Member");

    /// <summary>Staff of the sample gym.</summary>
    public static readonly IReadOnlyList<SampleMember> Staff = [Maya, Hadi];

    /// <summary>Members (role Member) of the sample gym.</summary>
    public static readonly IReadOnlyList<SampleMember> Members = [Layla, Omar, Sara, Karim, Nour, Rami];

    /// <summary>Everyone, staff first.</summary>
    public static readonly IReadOnlyList<SampleMember> Everyone = [.. Staff, .. Members];
}
