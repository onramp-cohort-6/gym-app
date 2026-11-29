using Core.Application.Features.Account.Commands.AddPhoneNumber;
using Core.Application.Features.Account.Commands.DeletePhoneNumber;
using Core.Application.Features.Account.Commands.UpdatePhoneNumber;
using Core.Application.Features.Account.Queries.GetMyPhoneNumbers;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration tests for the account-scoped phone number CRUD vertical slice
/// (<see cref="GetMyPhoneNumbersQuery"/>, <see cref="AddPhoneNumberCommand"/>,
/// <see cref="UpdatePhoneNumberCommand"/>, <see cref="DeletePhoneNumberCommand"/>).
/// A user's phone numbers were previously only reachable indirectly, one at a time, through
/// <c>UpdateMyProfileCommand</c>'s "primary phone number" convenience field — this slice is
/// the first place a user can list, add a second number, update, or delete any specific one.
/// </summary>
[Collection("Integration")]
public sealed class PhoneNumberManagementTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    /// <summary>A freshly seeded user has no phone numbers.</summary>
    [Fact]
    public async Task GetMyPhoneNumbers_returns_empty_for_fresh_user()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new GetMyPhoneNumbersQuery());

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!);
    }

    /// <summary>A newly added phone number must appear on a subsequent list read.</summary>
    [Fact]
    public async Task AddPhoneNumber_then_get_reflects_new_entry()
    {
        var user = await SeedUserAsync();

        await using var addCtx = As(user.Id, user.Email);
        var add = await addCtx.Sender.Send(new AddPhoneNumberCommand(Name: "Mobile", DialCode: "+1", Number: "555 0100"));
        Assert.True(add.IsSuccess, add.Error.Message);
        Assert.NotEqual(Guid.Empty, add.Value);

        await using var getCtx = As(user.Id, user.Email);
        var result = await getCtx.Sender.Send(new GetMyPhoneNumbersQuery());

        Assert.True(result.IsSuccess);
        var entry = Assert.Single(result.Value!);
        Assert.Equal(add.Value, entry.Id);
        Assert.Equal("Mobile", entry.Name);
        Assert.Equal("+1", entry.DialCode);
        Assert.Equal("555 0100", entry.Number);
    }

    /// <summary>A user may have more than one phone number — this is exactly what the old
    /// "primary phone number only" field on UpdateMyProfile could never support.</summary>
    [Fact]
    public async Task AddPhoneNumber_supports_multiple_numbers_per_user()
    {
        var user = await SeedUserAsync();

        await using var ctx1 = As(user.Id, user.Email);
        await ctx1.Sender.Send(new AddPhoneNumberCommand(Name: "Mobile", DialCode: "+1", Number: "555 0100"));

        await using var ctx2 = As(user.Id, user.Email);
        await ctx2.Sender.Send(new AddPhoneNumberCommand(Name: "Work", DialCode: "+1", Number: "555 0200"));

        await using var getCtx = As(user.Id, user.Email);
        var result = await getCtx.Sender.Send(new GetMyPhoneNumbersQuery());

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value!.Count);
        Assert.Contains(result.Value!, p => p.Name == "Mobile");
        Assert.Contains(result.Value!, p => p.Name == "Work");
    }

    /// <summary>An empty Number is rejected by validation before reaching the repository.</summary>
    [Fact]
    public async Task AddPhoneNumber_empty_number_is_rejected()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new AddPhoneNumberCommand(Name: null, DialCode: null, Number: ""));

        Assert.False(result.IsSuccess);
        Assert.Equal("Validation.Failed", result.Error.Code);
    }

    /// <summary>A Name longer than 50 characters is rejected by validation.</summary>
    [Fact]
    public async Task AddPhoneNumber_name_over_max_length_is_rejected()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new AddPhoneNumberCommand(Name: new string('a', 51), DialCode: null, Number: "555 0100"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Validation.Failed", result.Error.Code);
    }

    /// <summary>Updating only the Number must leave the existing Name and DialCode untouched.</summary>
    [Fact]
    public async Task UpdatePhoneNumber_partial_update_leaves_unset_fields_unchanged()
    {
        var user = await SeedUserAsync();

        await using var addCtx = As(user.Id, user.Email);
        var add = await addCtx.Sender.Send(new AddPhoneNumberCommand(Name: "Mobile", DialCode: "+1", Number: "555 0100"));

        await using var updateCtx = As(user.Id, user.Email);
        var update = await updateCtx.Sender.Send(new UpdatePhoneNumberCommand(add.Value, Name: null, DialCode: null, Number: "555 0199"));
        Assert.True(update.IsSuccess, update.Error.Message);

        await using var getCtx = As(user.Id, user.Email);
        var result = await getCtx.Sender.Send(new GetMyPhoneNumbersQuery());

        var entry = Assert.Single(result.Value!);
        Assert.Equal("Mobile", entry.Name);
        Assert.Equal("+1", entry.DialCode);
        Assert.Equal("555 0199", entry.Number);
    }

    /// <summary>Updating only Name must leave the existing DialCode and Number untouched.</summary>
    [Fact]
    public async Task UpdatePhoneNumber_can_update_name_alone()
    {
        var user = await SeedUserAsync();

        await using var addCtx = As(user.Id, user.Email);
        var add = await addCtx.Sender.Send(new AddPhoneNumberCommand(Name: "Mobile", DialCode: "+1", Number: "555 0100"));

        await using var updateCtx = As(user.Id, user.Email);
        var update = await updateCtx.Sender.Send(new UpdatePhoneNumberCommand(add.Value, Name: "Personal", DialCode: null, Number: null));
        Assert.True(update.IsSuccess, update.Error.Message);

        await using var getCtx = As(user.Id, user.Email);
        var result = await getCtx.Sender.Send(new GetMyPhoneNumbersQuery());

        var entry = Assert.Single(result.Value!);
        Assert.Equal("Personal", entry.Name);
        Assert.Equal("+1", entry.DialCode);
        Assert.Equal("555 0100", entry.Number);
    }

    /// <summary>Updating a phone number id that doesn't belong to (or exist for) the caller
    /// returns NotFound rather than silently succeeding or affecting another user's row.</summary>
    [Fact]
    public async Task UpdatePhoneNumber_unknown_id_returns_not_found()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new UpdatePhoneNumberCommand(Guid.NewGuid(), Name: "X", DialCode: null, Number: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("PhoneNumber.NotFound", result.Error.Code);
    }

    /// <summary>A phone number belonging to another user is scoped out — not just "not found
    /// for a random id" but specifically unreachable cross-user.</summary>
    [Fact]
    public async Task UpdatePhoneNumber_belonging_to_another_user_returns_not_found()
    {
        var owner = await SeedUserAsync();
        var otherUser = await SeedUserAsync();

        await using var addCtx = As(owner.Id, owner.Email);
        var add = await addCtx.Sender.Send(new AddPhoneNumberCommand(Name: "Mobile", DialCode: "+1", Number: "555 0100"));

        await using var ctx = As(otherUser.Id, otherUser.Email);
        var result = await ctx.Sender.Send(new UpdatePhoneNumberCommand(add.Value, Name: "Hijacked", DialCode: null, Number: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("PhoneNumber.NotFound", result.Error.Code);
    }

    /// <summary>A deleted phone number no longer appears on a subsequent list read.</summary>
    [Fact]
    public async Task DeletePhoneNumber_then_get_no_longer_reflects_it()
    {
        var user = await SeedUserAsync();

        await using var addCtx = As(user.Id, user.Email);
        var add = await addCtx.Sender.Send(new AddPhoneNumberCommand(Name: "Mobile", DialCode: "+1", Number: "555 0100"));

        await using var deleteCtx = As(user.Id, user.Email);
        var delete = await deleteCtx.Sender.Send(new DeletePhoneNumberCommand(add.Value));
        Assert.True(delete.IsSuccess, delete.Error.Message);

        await using var getCtx = As(user.Id, user.Email);
        var result = await getCtx.Sender.Send(new GetMyPhoneNumbersQuery());
        Assert.Empty(result.Value!);
    }

    /// <summary>Deleting an unknown phone number id returns NotFound rather than succeeding
    /// silently.</summary>
    [Fact]
    public async Task DeletePhoneNumber_unknown_id_returns_not_found()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new DeletePhoneNumberCommand(Guid.NewGuid()));

        Assert.False(result.IsSuccess);
        Assert.Equal("PhoneNumber.NotFound", result.Error.Code);
    }

    /// <summary>Every endpoint in this slice rejects an anonymous caller before touching the
    /// repository.</summary>
    [Fact]
    public async Task PhoneNumber_endpoints_reject_anonymous_caller()
    {
        await using var getCtx = AsAnon();
        var getResult = await getCtx.Sender.Send(new GetMyPhoneNumbersQuery());
        Assert.False(getResult.IsSuccess);
        Assert.Equal("Auth.Unauthorized", getResult.Error.Code);

        await using var addCtx = AsAnon();
        var addResult = await addCtx.Sender.Send(new AddPhoneNumberCommand(Name: null, DialCode: null, Number: "555 0100"));
        Assert.False(addResult.IsSuccess);
        Assert.Equal("Auth.Unauthorized", addResult.Error.Code);

        await using var updateCtx = AsAnon();
        var updateResult = await updateCtx.Sender.Send(new UpdatePhoneNumberCommand(Guid.NewGuid(), Name: null, DialCode: null, Number: null));
        Assert.False(updateResult.IsSuccess);
        Assert.Equal("Auth.Unauthorized", updateResult.Error.Code);

        await using var deleteCtx = AsAnon();
        var deleteResult = await deleteCtx.Sender.Send(new DeletePhoneNumberCommand(Guid.NewGuid()));
        Assert.False(deleteResult.IsSuccess);
        Assert.Equal("Auth.Unauthorized", deleteResult.Error.Code);
    }

    /// <summary>
    /// Inserts an active, non-deleted <see cref="User"/> directly via <see cref="IntegrationTestBase.SeedDb"/>
    /// with the standard <c>UserRoleId</c>, for use as an authenticated caller in these tests.
    /// </summary>
    private async Task<User> SeedUserAsync()
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"phone-{Uid()}@test.local",
            PasswordHash = "x",
            IsActive = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }
}
