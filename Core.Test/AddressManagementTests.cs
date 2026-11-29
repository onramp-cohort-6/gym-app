using Core.Application.Features.Account.Commands.AddAddress;
using Core.Application.Features.Account.Commands.DeleteAddress;
using Core.Application.Features.Account.Commands.UpdateAddress;
using Core.Application.Features.Account.Queries.GetMyAddresses;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration tests for the account-scoped address CRUD vertical slice
/// (<see cref="GetMyAddressesQuery"/>, <see cref="AddAddressCommand"/>,
/// <see cref="UpdateAddressCommand"/>, <see cref="DeleteAddressCommand"/>).
/// A user's addresses were previously only reachable indirectly, one at a time, through
/// <c>UpdateMyProfileCommand</c>'s "primary address" convenience fields — this slice is
/// the first place a user can list, add a second address, update, or delete any specific one.
/// Mirrors <see cref="PhoneNumberManagementTests"/> exactly.
/// </summary>
[Collection("Integration")]
public sealed class AddressManagementTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    /// <summary>A freshly seeded user has no addresses.</summary>
    [Fact]
    public async Task GetMyAddresses_returns_empty_for_fresh_user()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new GetMyAddressesQuery());

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!);
    }

    /// <summary>A newly added address must appear on a subsequent list read.</summary>
    [Fact]
    public async Task AddAddress_then_get_reflects_new_entry()
    {
        var user = await SeedUserAsync();

        await using var addCtx = As(user.Id, user.Email);
        var add = await addCtx.Sender.Send(new AddAddressCommand(
            Label: "Home", Street: "456 Side Rd", Floor: "2", City: "Manchester", PostalCode: "M1", Country: "GB"));
        Assert.True(add.IsSuccess, add.Error.Message);
        Assert.NotEqual(Guid.Empty, add.Value);

        await using var getCtx = As(user.Id, user.Email);
        var result = await getCtx.Sender.Send(new GetMyAddressesQuery());

        Assert.True(result.IsSuccess);
        var entry = Assert.Single(result.Value!);
        Assert.Equal(add.Value, entry.Id);
        Assert.Equal("Home", entry.Label);
        Assert.Equal("456 Side Rd", entry.Street);
        Assert.Equal("2", entry.Floor);
        Assert.Equal("Manchester", entry.City);
        Assert.Equal("M1", entry.PostalCode);
        Assert.Equal("GB", entry.Country);
    }

    /// <summary>A user may have more than one address — this is exactly what the old
    /// "primary address only" fields on UpdateMyProfile could never support.</summary>
    [Fact]
    public async Task AddAddress_supports_multiple_addresses_per_user()
    {
        var user = await SeedUserAsync();

        await using var ctx1 = As(user.Id, user.Email);
        await ctx1.Sender.Send(new AddAddressCommand(
            Label: "Home", Street: "456 Side Rd", Floor: null, City: "Manchester", PostalCode: "M1", Country: "GB"));

        await using var ctx2 = As(user.Id, user.Email);
        await ctx2.Sender.Send(new AddAddressCommand(
            Label: "Work", Street: "1 Corp Ave", Floor: null, City: "London", PostalCode: "EC1", Country: "GB"));

        await using var getCtx = As(user.Id, user.Email);
        var result = await getCtx.Sender.Send(new GetMyAddressesQuery());

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value!.Count);
        Assert.Contains(result.Value!, a => a.Label == "Home");
        Assert.Contains(result.Value!, a => a.Label == "Work");
    }

    /// <summary>An empty Street is rejected by validation before reaching the repository.</summary>
    [Fact]
    public async Task AddAddress_empty_street_is_rejected()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new AddAddressCommand(
            Label: null, Street: "", Floor: null, City: "Manchester", PostalCode: "M1", Country: "GB"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Validation.Failed", result.Error.Code);
    }

    /// <summary>A Label longer than 100 characters is rejected by validation.</summary>
    [Fact]
    public async Task AddAddress_label_over_max_length_is_rejected()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new AddAddressCommand(
            Label: new string('a', 101), Street: "456 Side Rd", Floor: null, City: "Manchester", PostalCode: "M1", Country: "GB"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Validation.Failed", result.Error.Code);
    }

    /// <summary>Updating only the Street must leave the existing Label and other fields unchanged.</summary>
    [Fact]
    public async Task UpdateAddress_partial_update_leaves_unset_fields_unchanged()
    {
        var user = await SeedUserAsync();

        await using var addCtx = As(user.Id, user.Email);
        var add = await addCtx.Sender.Send(new AddAddressCommand(
            Label: "Home", Street: "456 Side Rd", Floor: null, City: "Manchester", PostalCode: "M1", Country: "GB"));

        await using var updateCtx = As(user.Id, user.Email);
        var update = await updateCtx.Sender.Send(new UpdateAddressCommand(
            add.Value, Label: null, Street: "789 New Rd", Floor: null, City: null, PostalCode: null, Country: null));
        Assert.True(update.IsSuccess, update.Error.Message);

        await using var getCtx = As(user.Id, user.Email);
        var result = await getCtx.Sender.Send(new GetMyAddressesQuery());

        var entry = Assert.Single(result.Value!);
        Assert.Equal("Home", entry.Label);
        Assert.Equal("789 New Rd", entry.Street);
        Assert.Equal("Manchester", entry.City);
        Assert.Equal("M1", entry.PostalCode);
        Assert.Equal("GB", entry.Country);
    }

    /// <summary>Updating only Label must leave the existing Street and other fields untouched.</summary>
    [Fact]
    public async Task UpdateAddress_can_update_label_alone()
    {
        var user = await SeedUserAsync();

        await using var addCtx = As(user.Id, user.Email);
        var add = await addCtx.Sender.Send(new AddAddressCommand(
            Label: "Home", Street: "456 Side Rd", Floor: null, City: "Manchester", PostalCode: "M1", Country: "GB"));

        await using var updateCtx = As(user.Id, user.Email);
        var update = await updateCtx.Sender.Send(new UpdateAddressCommand(
            add.Value, Label: "Weekend House", Street: null, Floor: null, City: null, PostalCode: null, Country: null));
        Assert.True(update.IsSuccess, update.Error.Message);

        await using var getCtx = As(user.Id, user.Email);
        var result = await getCtx.Sender.Send(new GetMyAddressesQuery());

        var entry = Assert.Single(result.Value!);
        Assert.Equal("Weekend House", entry.Label);
        Assert.Equal("456 Side Rd", entry.Street);
    }

    /// <summary>Updating an address id that doesn't belong to (or exist for) the caller
    /// returns NotFound rather than silently succeeding or affecting another user's row.</summary>
    [Fact]
    public async Task UpdateAddress_unknown_id_returns_not_found()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new UpdateAddressCommand(
            Guid.NewGuid(), Label: "X", Street: null, Floor: null, City: null, PostalCode: null, Country: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Address.NotFound", result.Error.Code);
    }

    /// <summary>An address belonging to another user is scoped out — not just "not found
    /// for a random id" but specifically unreachable cross-user.</summary>
    [Fact]
    public async Task UpdateAddress_belonging_to_another_user_returns_not_found()
    {
        var owner = await SeedUserAsync();
        var otherUser = await SeedUserAsync();

        await using var addCtx = As(owner.Id, owner.Email);
        var add = await addCtx.Sender.Send(new AddAddressCommand(
            Label: "Home", Street: "456 Side Rd", Floor: null, City: "Manchester", PostalCode: "M1", Country: "GB"));

        await using var ctx = As(otherUser.Id, otherUser.Email);
        var result = await ctx.Sender.Send(new UpdateAddressCommand(
            add.Value, Label: "Hijacked", Street: null, Floor: null, City: null, PostalCode: null, Country: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Address.NotFound", result.Error.Code);
    }

    /// <summary>A deleted address no longer appears on a subsequent list read.</summary>
    [Fact]
    public async Task DeleteAddress_then_get_no_longer_reflects_it()
    {
        var user = await SeedUserAsync();

        await using var addCtx = As(user.Id, user.Email);
        var add = await addCtx.Sender.Send(new AddAddressCommand(
            Label: "Home", Street: "456 Side Rd", Floor: null, City: "Manchester", PostalCode: "M1", Country: "GB"));

        await using var deleteCtx = As(user.Id, user.Email);
        var delete = await deleteCtx.Sender.Send(new DeleteAddressCommand(add.Value));
        Assert.True(delete.IsSuccess, delete.Error.Message);

        await using var getCtx = As(user.Id, user.Email);
        var result = await getCtx.Sender.Send(new GetMyAddressesQuery());
        Assert.Empty(result.Value!);
    }

    /// <summary>Deleting an unknown address id returns NotFound rather than succeeding
    /// silently.</summary>
    [Fact]
    public async Task DeleteAddress_unknown_id_returns_not_found()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new DeleteAddressCommand(Guid.NewGuid()));

        Assert.False(result.IsSuccess);
        Assert.Equal("Address.NotFound", result.Error.Code);
    }

    /// <summary>Every endpoint in this slice rejects an anonymous caller before touching the
    /// repository.</summary>
    [Fact]
    public async Task Address_endpoints_reject_anonymous_caller()
    {
        await using var getCtx = AsAnon();
        var getResult = await getCtx.Sender.Send(new GetMyAddressesQuery());
        Assert.False(getResult.IsSuccess);
        Assert.Equal("Auth.Unauthorized", getResult.Error.Code);

        await using var addCtx = AsAnon();
        var addResult = await addCtx.Sender.Send(new AddAddressCommand(
            Label: null, Street: "456 Side Rd", Floor: null, City: "Manchester", PostalCode: "M1", Country: "GB"));
        Assert.False(addResult.IsSuccess);
        Assert.Equal("Auth.Unauthorized", addResult.Error.Code);

        await using var updateCtx = AsAnon();
        var updateResult = await updateCtx.Sender.Send(new UpdateAddressCommand(
            Guid.NewGuid(), Label: null, Street: null, Floor: null, City: null, PostalCode: null, Country: null));
        Assert.False(updateResult.IsSuccess);
        Assert.Equal("Auth.Unauthorized", updateResult.Error.Code);

        await using var deleteCtx = AsAnon();
        var deleteResult = await deleteCtx.Sender.Send(new DeleteAddressCommand(Guid.NewGuid()));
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
            Email = $"address-{Uid()}@test.local",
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
