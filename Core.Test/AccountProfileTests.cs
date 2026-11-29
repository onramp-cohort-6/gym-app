using Core.Application.Common;
using Core.Application.Features.Account.Commands.UpdateMyProfile;
using Core.Application.Features.Account.Queries.GetMyProfile;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Core.Test;

[Collection("Integration")]
public sealed class AccountProfileTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    /// <summary>
    /// A freshly seeded user with no profile fields set should read back with empty strings,
    /// never nulls, for every optional field.
    /// </summary>
    [Fact]
    public async Task GetMyProfile_returns_empty_strings_for_fresh_user()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new GetMyProfileQuery());

        Assert.True(result.IsSuccess, result.Error.Message);
        Assert.Equal(user.Email, result.Value!.Email);
        Assert.Equal(string.Empty, result.Value.FirstName);
        Assert.Equal(string.Empty, result.Value.LastName);
    }

    /// <summary>
    /// Every field accepted by <see cref="UpdateMyProfileCommand"/>, including
    /// <c>PhoneNumber</c> and <c>Birthday</c> (as YYYY-MM-DD), must
    /// round-trip through <see cref="GetMyProfileQuery"/>.
    /// </summary>
    [Fact]
    public async Task UpdateMyProfile_then_GetMyProfile_reflects_changes()
    {
        var user = await SeedUserAsync();

        await using var updateCtx = As(user.Id, user.Email);
        var update = await updateCtx.Sender.Send(new UpdateMyProfileCommand(
            FirstName: "Alice",
            LastName: "Smith",
            Birthday: "1990-01-15",
            PhoneNumber: "+44 7700 900001",
            Address: "1 High Street",
            Postcode: "SW1A 1AA",
            City: "London",
            Country: "GB"));

        Assert.True(update.IsSuccess, update.Error.Message);

        await using var getCtx = As(user.Id, user.Email);
        var profile = await getCtx.Sender.Send(new GetMyProfileQuery());

        Assert.True(profile.IsSuccess);
        Assert.Equal("Alice", profile.Value!.FirstName);
        Assert.Equal("Smith", profile.Value.LastName);
        Assert.Equal("1990-01-15", profile.Value.Birthday);
        Assert.Equal("+44 7700 900001", profile.Value.PhoneNumber);
        Assert.Equal("1 High Street", profile.Value.Address);
        Assert.Equal("SW1A 1AA", profile.Value.Postcode);
        Assert.Equal("London", profile.Value.City);
        Assert.Equal("GB", profile.Value.Country);
    }

    /// <summary>
    /// Gender round-trips through UpdateMyProfile/GetMyProfile the same way as every other
    /// partial-update field, and a fresh user reads back null since there's no sensible
    /// default to fall back to.
    /// </summary>
    [Fact]
    public async Task UpdateMyProfile_gender_round_trip()
    {
        var user = await SeedUserAsync();

        await using var freshCtx = As(user.Id, user.Email);
        var fresh = await freshCtx.Sender.Send(new GetMyProfileQuery());
        Assert.True(fresh.IsSuccess);
        Assert.Null(fresh.Value!.Gender);

        await using var updateCtx = As(user.Id, user.Email);
        var update = await updateCtx.Sender.Send(new UpdateMyProfileCommand(
            FirstName: null, LastName: null, Birthday: null,
            PhoneNumber: null, Address: null, Postcode: null,
            City: null, Country: null,
            Gender: Gender.Female));
        Assert.True(update.IsSuccess, update.Error.Message);

        await using var getCtx = As(user.Id, user.Email);
        var profile = await getCtx.Sender.Send(new GetMyProfileQuery());

        Assert.True(profile.IsSuccess);
        Assert.Equal(Gender.Female, profile.Value!.Gender);
    }

    /// <summary>
    /// Gender only accepts the two defined enum values — an out-of-range int (bound from JSON
    /// as a raw number) must be rejected by <c>IsInEnum()</c> rather than silently persisted.
    /// </summary>
    [Fact]
    public async Task UpdateMyProfile_invalid_gender_is_rejected()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new UpdateMyProfileCommand(
            FirstName: null, LastName: null, Birthday: null,
            PhoneNumber: null, Address: null, Postcode: null,
            City: null, Country: null,
            Gender: (Gender)99));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
    }

    /// <summary>
    /// <c>Birthday</c> must be rejected unless it is a real YYYY-MM-DD calendar date in the past.
    /// </summary>
    [Theory]
    [InlineData("15011990")]
    [InlineData("15/01/1990")]
    [InlineData("1990-13-01")]
    [InlineData("not-a-date")]
    public async Task UpdateMyProfile_rejects_a_birthday_that_is_not_a_past_calendar_date(string invalidBirthday)
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new UpdateMyProfileCommand(
            FirstName: null, LastName: null, Birthday: invalidBirthday,
            PhoneNumber: null, Address: null, Postcode: null, City: null, Country: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Validation.Failed", result.Error.Code);
    }

    /// <summary>
    /// Fields omitted (null) from a subsequent update must not overwrite values set by a
    /// previous update — only fields explicitly present in the command are applied.
    /// </summary>
    [Fact]
    public async Task UpdateMyProfile_partial_update_leaves_unset_fields_unchanged()
    {
        var user = await SeedUserAsync();

        await using var ctx1 = As(user.Id, user.Email);
        await ctx1.Sender.Send(new UpdateMyProfileCommand(
            FirstName: "Bob", LastName: "Jones", Birthday: null,
            PhoneNumber: "+1 555 0100", Address: null, Postcode: null, City: null, Country: null));

        await using var ctx2 = As(user.Id, user.Email);
        await ctx2.Sender.Send(new UpdateMyProfileCommand(
            FirstName: null, LastName: null, Birthday: null,
            PhoneNumber: "+1 555 0200", Address: null, Postcode: null, City: null, Country: null));

        await using var ctx3 = As(user.Id, user.Email);
        var profile = await ctx3.Sender.Send(new GetMyProfileQuery());

        Assert.True(profile.IsSuccess);
        Assert.Equal("Bob", profile.Value!.FirstName);
        Assert.Equal("Jones", profile.Value.LastName);
        Assert.Equal("+1 555 0200", profile.Value.PhoneNumber);
    }

    /// <summary>
    /// <see cref="GetMyProfileQuery"/> must be rejected before touching the repository when
    /// there is no authenticated caller.
    /// </summary>
    [Fact]
    public async Task GetMyProfile_anonymous_returns_unauthorized()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new GetMyProfileQuery());
        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    /// <summary>
    /// <see cref="UpdateMyProfileCommand"/> must be rejected before touching the repository when
    /// there is no authenticated caller.
    /// </summary>
    [Fact]
    public async Task UpdateMyProfile_anonymous_returns_unauthorized()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new UpdateMyProfileCommand(
            FirstName: "Anon", LastName: null, Birthday: null,
            PhoneNumber: null, Address: null, Postcode: null, City: null, Country: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    /// <summary>
    /// <see cref="CallerContextService"/>'s active/deleted gate must reject a soft-deleted
    /// user before <see cref="GetMyProfileQueryHandler"/> loads a profile.
    /// </summary>
    [Fact]
    public async Task GetMyProfile_for_deleted_user_returns_unauthorized()
    {
        var user = await SeedUserAsync(isDeleted: true);

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new GetMyProfileQuery());

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    /// <summary>
    /// <see cref="CallerContextService"/>'s active/deleted gate must reject a deactivated
    /// user before <see cref="GetMyProfileQueryHandler"/> loads a profile.
    /// </summary>
    [Fact]
    public async Task GetMyProfile_for_inactive_user_returns_unauthorized()
    {
        var user = await SeedUserAsync(isActive: false);

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new GetMyProfileQuery());

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    /// <summary>
    /// <see cref="CallerContextService"/>'s active/deleted gate must reject a soft-deleted
    /// user before <see cref="UpdateMyProfileCommandHandler"/> applies any change.
    /// </summary>
    [Fact]
    public async Task UpdateMyProfile_for_deleted_user_returns_unauthorized()
    {
        var user = await SeedUserAsync(isDeleted: true);

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new UpdateMyProfileCommand(
            FirstName: "Ghost", LastName: null, Birthday: null,
            PhoneNumber: null, Address: null, Postcode: null, City: null, Country: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    /// <summary>
    /// <see cref="CallerContextService"/>'s active/deleted gate must reject a deactivated
    /// user before <see cref="UpdateMyProfileCommandHandler"/> applies any change.
    /// </summary>
    [Fact]
    public async Task UpdateMyProfile_for_inactive_user_returns_unauthorized()
    {
        var user = await SeedUserAsync(isActive: false);

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new UpdateMyProfileCommand(
            FirstName: "Dormant", LastName: null, Birthday: null,
            PhoneNumber: null, Address: null, Postcode: null, City: null, Country: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    /// <summary>
    /// Sending a command with only <c>FirstName</c> set must change that field alone —
    /// every other profile field must remain at its fresh-user default (empty string).
    /// </summary>
    [Fact]
    public async Task UpdateMyProfile_minimal_single_field_update_leaves_rest_default()
    {
        var user = await SeedUserAsync();

        await using var updateCtx = As(user.Id, user.Email);
        var update = await updateCtx.Sender.Send(new UpdateMyProfileCommand(
            FirstName: "Solo", LastName: null, Birthday: null,
            PhoneNumber: null, Address: null, Postcode: null, City: null, Country: null));

        Assert.True(update.IsSuccess, update.Error.Message);

        await using var getCtx = As(user.Id, user.Email);
        var profile = await getCtx.Sender.Send(new GetMyProfileQuery());

        Assert.True(profile.IsSuccess, profile.Error.Message);
        Assert.Equal("Solo", profile.Value!.FirstName);
        Assert.Equal(string.Empty, profile.Value.LastName);
        Assert.Equal(string.Empty, profile.Value.Birthday);
        Assert.Equal(string.Empty, profile.Value.PhoneNumber);
        Assert.Equal(string.Empty, profile.Value.Address);
        Assert.Equal(string.Empty, profile.Value.Postcode);
        Assert.Equal(string.Empty, profile.Value.City);
        Assert.Equal(string.Empty, profile.Value.Country);
    }

    /// <summary>
    /// Every field on <see cref="UpdateMyProfileCommand"/> must persist to the database —
    /// verified via a direct <see cref="SeedDb"/> read-back rather than the query handler, so
    /// this is independent of any bug in <see cref="GetMyProfileQueryHandler"/>'s projection.
    /// The phone number persists into the new <c>PhoneNumbers</c> child table, not a column
    /// on the user row itself.
    /// </summary>
    [Fact]
    public async Task UpdateMyProfile_persists_every_field_including_phone_and_birthday()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var update = await ctx.Sender.Send(new UpdateMyProfileCommand(
            FirstName: "Carol",
            LastName: "Danvers",
            Birthday: "1985-03-10",
            PhoneNumber: "+1 555 0100",
            Address: "10 Downing St",
            Postcode: "SW1A 2AA",
            City: "New York",
            Country: "US"));

        Assert.True(update.IsSuccess, update.Error.Message);

        var persisted = await ReloadUserWithProfileCollectionsAsync(user.Id);
        Assert.Equal("Carol", persisted.FirstName);
        Assert.Equal("Danvers", persisted.LastName);
        Assert.Equal("1985-03-10", persisted.DateOfBirth);
        Assert.Equal("+1 555 0100", persisted.PhoneNumbers.Single().Number);

        var address = Assert.Single(persisted.Addresses);
        Assert.Equal("10 Downing St", address.Street);
        Assert.Equal("SW1A 2AA", address.PostalCode);
        Assert.Equal("New York", address.City);
        Assert.Equal("US", address.Country);
    }

    /// <summary>
    /// Sending the exact same <see cref="UpdateMyProfileCommand"/> twice must succeed both
    /// times and leave the persisted state identical to a single application.
    /// </summary>
    [Fact]
    public async Task UpdateMyProfile_applied_twice_with_same_values_is_idempotent()
    {
        var user = await SeedUserAsync();
        var command = new UpdateMyProfileCommand(
            FirstName: "Dana",
            LastName: "Scully",
            Birthday: "1988-07-22",
            PhoneNumber: "+1 555 0111",
            Address: "935 Pennsylvania Ave",
            Postcode: "20535",
            City: "Washington",
            Country: "US");

        await using (var ctx1 = As(user.Id, user.Email))
        {
            var first = await ctx1.Sender.Send(command);
            Assert.True(first.IsSuccess, first.Error.Message);
        }

        await using (var ctx2 = As(user.Id, user.Email))
        {
            var second = await ctx2.Sender.Send(command);
            Assert.True(second.IsSuccess, second.Error.Message);
        }

        var persisted = await ReloadUserWithProfileCollectionsAsync(user.Id);
        Assert.Equal("Dana", persisted.FirstName);
        Assert.Equal("Scully", persisted.LastName);
        Assert.Equal("1988-07-22", persisted.DateOfBirth);
        Assert.Equal("+1 555 0111", persisted.PhoneNumbers.Single().Number);

        var address = Assert.Single(persisted.Addresses);
        Assert.Equal("935 Pennsylvania Ave", address.Street);
        Assert.Equal("20535", address.PostalCode);
        Assert.Equal("Washington", address.City);
        Assert.Equal("US", address.Country);
    }

    /// <summary>
    /// <see cref="GetMyProfileQueryHandler"/> projects <c>User.ProfilePicUrl</c> into the
    /// response's <c>Img</c> field.
    /// </summary>
    [Fact]
    public async Task GetMyProfile_projects_profile_pic_url_into_img_field()
    {
        var user = await SeedUserAsync(profilePicUrl: "https://cdn.test.local/avatars/example.webp");

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new GetMyProfileQuery());

        Assert.True(result.IsSuccess, result.Error.Message);
        Assert.Equal("https://cdn.test.local/avatars/example.webp", result.Value!.Img);
    }

    /// <summary>
    /// The first-time address creation branch of <see cref="UpdateMyProfileCommandHandler"/>
    /// must default every omitted address sub-field to <see cref="string.Empty"/>, never null.
    /// </summary>
    [Fact]
    public async Task UpdateMyProfile_creates_address_with_empty_defaults_for_omitted_fields()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var update = await ctx.Sender.Send(new UpdateMyProfileCommand(
            FirstName: null, LastName: null, Birthday: null,
            PhoneNumber: null,
            Address: null, Postcode: null, City: null, Country: "FR"));

        Assert.True(update.IsSuccess, update.Error.Message);

        var persisted = await ReloadUserWithProfileCollectionsAsync(user.Id);
        var address = Assert.Single(persisted.Addresses);
        Assert.Equal(string.Empty, address.Street);
        Assert.Equal(string.Empty, address.PostalCode);
        Assert.Equal(string.Empty, address.City);
        Assert.Equal("FR", address.Country);
    }

    /// <summary>
    /// Once an address exists, updating a single address sub-field must merge into the
    /// existing row rather than replacing it — every other previously-set sub-field must
    /// survive unchanged.
    /// </summary>
    [Fact]
    public async Task UpdateMyProfile_partial_address_update_preserves_other_address_fields()
    {
        var user = await SeedUserAsync();

        await using (var ctx1 = As(user.Id, user.Email))
        {
            var first = await ctx1.Sender.Send(new UpdateMyProfileCommand(
                FirstName: null, LastName: null, Birthday: null,
                PhoneNumber: null,
                Address: "221B Baker Street", Postcode: "NW1 6XE", City: "London", Country: "GB"));
            Assert.True(first.IsSuccess, first.Error.Message);
        }

        await using (var ctx2 = As(user.Id, user.Email))
        {
            var second = await ctx2.Sender.Send(new UpdateMyProfileCommand(
                FirstName: null, LastName: null, Birthday: null,
                PhoneNumber: null,
                Address: "10 Downing Street", Postcode: null, City: null, Country: null));
            Assert.True(second.IsSuccess, second.Error.Message);
        }

        var persisted = await ReloadUserWithProfileCollectionsAsync(user.Id);
        var address = Assert.Single(persisted.Addresses);
        Assert.Equal("10 Downing Street", address.Street);
        Assert.Equal("NW1 6XE", address.PostalCode);
        Assert.Equal("London", address.City);
        Assert.Equal("GB", address.Country);
    }

    /// <summary>
    /// <c>FirstName</c> must be accepted at exactly 100 characters and rejected at 101,
    /// per the <c>MaximumLength(100)</c> rule in <see cref="UpdateMyProfileCommandValidator"/>.
    /// </summary>
    [Theory]
    [InlineData(100, true)]
    [InlineData(101, false)]
    public async Task UpdateMyProfile_rejects_names_over_max_length(int length, bool expectedSuccess)
    {
        var user = await SeedUserAsync();
        var firstName = new string('A', length);

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new UpdateMyProfileCommand(
            FirstName: firstName, LastName: null, Birthday: null,
            PhoneNumber: null, Address: null, Postcode: null, City: null, Country: null));

        Assert.Equal(expectedSuccess, result.IsSuccess);
        if (!expectedSuccess)
            Assert.Equal("Validation.Failed", result.Error.Code);
    }

    /// <summary>
    /// <c>LastName</c> must be accepted at exactly 100 characters and rejected at 101,
    /// per the <c>MaximumLength(100)</c> rule in <see cref="UpdateMyProfileCommandValidator"/>.
    /// </summary>
    [Theory]
    [InlineData(100, true)]
    [InlineData(101, false)]
    public async Task UpdateMyProfile_rejects_last_name_over_max_length(int length, bool expectedSuccess)
    {
        var user = await SeedUserAsync();
        var lastName = new string('B', length);

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new UpdateMyProfileCommand(
            FirstName: null, LastName: lastName, Birthday: null,
            PhoneNumber: null, Address: null, Postcode: null, City: null, Country: null));

        Assert.Equal(expectedSuccess, result.IsSuccess);
        if (!expectedSuccess)
            Assert.Equal("Validation.Failed", result.Error.Code);
    }

    /// <summary>
    /// <c>PhoneNumber</c> must be accepted at exactly 50 characters and rejected at 51,
    /// per the <c>MaximumLength(50)</c> rule in <see cref="UpdateMyProfileCommandValidator"/>.
    /// </summary>
    [Theory]
    [InlineData(50, true)]
    [InlineData(51, false)]
    public async Task UpdateMyProfile_rejects_phone_number_over_max_length(int length, bool expectedSuccess)
    {
        var user = await SeedUserAsync();
        var phoneNumber = new string('1', length);

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new UpdateMyProfileCommand(
            FirstName: null, LastName: null, Birthday: null,
            PhoneNumber: phoneNumber, Address: null, Postcode: null, City: null, Country: null));

        Assert.Equal(expectedSuccess, result.IsSuccess);
        if (!expectedSuccess)
            Assert.Equal("Validation.Failed", result.Error.Code);
    }

    /// <summary>
    /// Multiple simultaneous length violations (<c>FirstName</c>, <c>LastName</c> and
    /// <c>PhoneNumber</c> all over their limits) must still collapse into a single
    /// <c>Validation.Failed</c> result, not multiple independent failures.
    /// </summary>
    [Fact]
    public async Task UpdateMyProfile_rejects_multiple_simultaneous_length_violations()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new UpdateMyProfileCommand(
            FirstName: new string('A', 101),
            LastName: new string('B', 101),
            Birthday: null,
            PhoneNumber: new string('1', 51),
            Address: null, Postcode: null, City: null, Country: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Validation.Failed", result.Error.Code);
    }

    /// <summary>
    /// All three length-limited fields at exactly their maximum (100/100/50) must be accepted
    /// in a single command.
    /// </summary>
    [Fact]
    public async Task UpdateMyProfile_accepts_all_fields_at_exact_max_length()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new UpdateMyProfileCommand(
            FirstName: new string('A', 100),
            LastName: new string('B', 100),
            Birthday: null,
            PhoneNumber: new string('1', 50),
            Address: null, Postcode: null, City: null, Country: null));

        Assert.True(result.IsSuccess, result.Error.Message);
    }

    /// <summary>
    /// Seeds a user directly via <see cref="SeedDb"/>, bypassing the audit interceptor.
    /// Defaults to an active, non-deleted user with no profile picture; override the flags to
    /// test the <c>CallerContextService</c> active/deleted gate or profile-picture projection.
    /// </summary>
    private async Task<User> SeedUserAsync(bool isActive = true, bool isDeleted = false, string? profilePicUrl = null)
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"profile-{Uid()}@test.local",
            PasswordHash = "x",
            IsActive = isActive,
            IsDeleted = isDeleted,
            ProfilePicUrl = profilePicUrl,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    /// <summary>
    /// Reloads a user with its addresses and phone numbers directly from the database via
    /// <see cref="SeedDb"/>, independent of the query handler, for asserting on raw persisted
    /// state.
    /// </summary>
    private async Task<User> ReloadUserWithProfileCollectionsAsync(Guid userId)
    {
        await using var db = SeedDb();
        return await db.Users
            .Include(u => u.Addresses)
            .Include(u => u.PhoneNumbers)
            .FirstAsync(u => u.Id == userId);
    }
}
