using Core.Application.Features.Account.Commands.AddSocialLink;
using Core.Application.Features.Account.Commands.DeleteSocialLink;
using Core.Application.Features.Account.Commands.UpdateSocialLink;
using Core.Application.Features.Account.Queries.GetMySocialLinks;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration tests for the account-scoped social link CRUD vertical slice
/// (<see cref="GetMySocialLinksQuery"/>, <see cref="AddSocialLinkCommand"/>,
/// <see cref="UpdateSocialLinkCommand"/>, <see cref="DeleteSocialLinkCommand"/>).
/// Mirrors <see cref="PhoneNumberManagementTests"/> and <see cref="AddressManagementTests"/> exactly.
/// </summary>
[Collection("Integration")]
public sealed class SocialLinkManagementTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    /// <summary>A freshly seeded user has no social links.</summary>
    [Fact]
    public async Task GetMySocialLinks_returns_empty_for_fresh_user()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new GetMySocialLinksQuery());

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!);
    }

    /// <summary>A newly added social link must appear on a subsequent list read.</summary>
    [Fact]
    public async Task AddSocialLink_then_get_reflects_new_entry()
    {
        var user = await SeedUserAsync();

        await using var addCtx = As(user.Id, user.Email);
        var add = await addCtx.Sender.Send(new AddSocialLinkCommand(Name: "Facebook", Link: "fb.com/jsmith"));
        Assert.True(add.IsSuccess, add.Error.Message);
        Assert.NotEqual(Guid.Empty, add.Value);

        await using var getCtx = As(user.Id, user.Email);
        var result = await getCtx.Sender.Send(new GetMySocialLinksQuery());

        Assert.True(result.IsSuccess);
        var entry = Assert.Single(result.Value!);
        Assert.Equal(add.Value, entry.Id);
        Assert.Equal("Facebook", entry.Name);
        Assert.Equal("fb.com/jsmith", entry.Link);
    }

    /// <summary>A user may have more than one social link.</summary>
    [Fact]
    public async Task AddSocialLink_supports_multiple_links_per_user()
    {
        var user = await SeedUserAsync();

        await using var ctx1 = As(user.Id, user.Email);
        await ctx1.Sender.Send(new AddSocialLinkCommand(Name: "Facebook", Link: "fb.com/jsmith"));

        await using var ctx2 = As(user.Id, user.Email);
        await ctx2.Sender.Send(new AddSocialLinkCommand(Name: "Twitter", Link: "@jsmith"));

        await using var getCtx = As(user.Id, user.Email);
        var result = await getCtx.Sender.Send(new GetMySocialLinksQuery());

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value!.Count);
        Assert.Contains(result.Value!, s => s.Name == "Facebook" && s.Link == "fb.com/jsmith");
        Assert.Contains(result.Value!, s => s.Name == "Twitter" && s.Link == "@jsmith");
    }

    /// <summary>An empty Name is rejected by validation before reaching the repository.</summary>
    [Fact]
    public async Task AddSocialLink_empty_name_is_rejected()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new AddSocialLinkCommand(Name: "", Link: "fb.com/jsmith"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Validation.Failed", result.Error.Code);
    }

    /// <summary>An empty Link is rejected by validation before reaching the repository.</summary>
    [Fact]
    public async Task AddSocialLink_empty_link_is_rejected()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new AddSocialLinkCommand(Name: "Facebook", Link: ""));

        Assert.False(result.IsSuccess);
        Assert.Equal("Validation.Failed", result.Error.Code);
    }

    /// <summary>A Name longer than 50 characters is rejected by validation.</summary>
    [Fact]
    public async Task AddSocialLink_name_over_max_length_is_rejected()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new AddSocialLinkCommand(Name: new string('a', 51), Link: "fb.com/jsmith"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Validation.Failed", result.Error.Code);
    }

    /// <summary>Updating only the Link must leave the existing Name untouched.</summary>
    [Fact]
    public async Task UpdateSocialLink_partial_update_leaves_unset_fields_unchanged()
    {
        var user = await SeedUserAsync();

        await using var addCtx = As(user.Id, user.Email);
        var add = await addCtx.Sender.Send(new AddSocialLinkCommand(Name: "Facebook", Link: "fb.com/jsmith"));

        await using var updateCtx = As(user.Id, user.Email);
        var update = await updateCtx.Sender.Send(new UpdateSocialLinkCommand(add.Value, Name: null, Link: "fb.com/johnsmith"));
        Assert.True(update.IsSuccess, update.Error.Message);

        await using var getCtx = As(user.Id, user.Email);
        var result = await getCtx.Sender.Send(new GetMySocialLinksQuery());

        var entry = Assert.Single(result.Value!);
        Assert.Equal("Facebook", entry.Name);
        Assert.Equal("fb.com/johnsmith", entry.Link);
    }

    /// <summary>Updating only Name must leave the existing Link untouched.</summary>
    [Fact]
    public async Task UpdateSocialLink_can_update_name_alone()
    {
        var user = await SeedUserAsync();

        await using var addCtx = As(user.Id, user.Email);
        var add = await addCtx.Sender.Send(new AddSocialLinkCommand(Name: "Facebook", Link: "fb.com/jsmith"));

        await using var updateCtx = As(user.Id, user.Email);
        var update = await updateCtx.Sender.Send(new UpdateSocialLinkCommand(add.Value, Name: "Instagram", Link: null));
        Assert.True(update.IsSuccess, update.Error.Message);

        await using var getCtx = As(user.Id, user.Email);
        var result = await getCtx.Sender.Send(new GetMySocialLinksQuery());

        var entry = Assert.Single(result.Value!);
        Assert.Equal("Instagram", entry.Name);
        Assert.Equal("fb.com/jsmith", entry.Link);
    }

    /// <summary>Updating a social link id that doesn't belong to (or exist for) the caller
    /// returns NotFound rather than silently succeeding or affecting another user's row.</summary>
    [Fact]
    public async Task UpdateSocialLink_unknown_id_returns_not_found()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new UpdateSocialLinkCommand(Guid.NewGuid(), Name: "X", Link: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("SocialLink.NotFound", result.Error.Code);
    }

    /// <summary>A social link belonging to another user is scoped out — not just "not found
    /// for a random id" but specifically unreachable cross-user.</summary>
    [Fact]
    public async Task UpdateSocialLink_belonging_to_another_user_returns_not_found()
    {
        var owner = await SeedUserAsync();
        var otherUser = await SeedUserAsync();

        await using var addCtx = As(owner.Id, owner.Email);
        var add = await addCtx.Sender.Send(new AddSocialLinkCommand(Name: "Facebook", Link: "fb.com/jsmith"));

        await using var ctx = As(otherUser.Id, otherUser.Email);
        var result = await ctx.Sender.Send(new UpdateSocialLinkCommand(add.Value, Name: "Hijacked", Link: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("SocialLink.NotFound", result.Error.Code);
    }

    /// <summary>A deleted social link no longer appears on a subsequent list read.</summary>
    [Fact]
    public async Task DeleteSocialLink_then_get_no_longer_reflects_it()
    {
        var user = await SeedUserAsync();

        await using var addCtx = As(user.Id, user.Email);
        var add = await addCtx.Sender.Send(new AddSocialLinkCommand(Name: "Facebook", Link: "fb.com/jsmith"));

        await using var deleteCtx = As(user.Id, user.Email);
        var delete = await deleteCtx.Sender.Send(new DeleteSocialLinkCommand(add.Value));
        Assert.True(delete.IsSuccess, delete.Error.Message);

        await using var getCtx = As(user.Id, user.Email);
        var result = await getCtx.Sender.Send(new GetMySocialLinksQuery());
        Assert.Empty(result.Value!);
    }

    /// <summary>Deleting an unknown social link id returns NotFound rather than succeeding
    /// silently.</summary>
    [Fact]
    public async Task DeleteSocialLink_unknown_id_returns_not_found()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new DeleteSocialLinkCommand(Guid.NewGuid()));

        Assert.False(result.IsSuccess);
        Assert.Equal("SocialLink.NotFound", result.Error.Code);
    }

    /// <summary>Every endpoint in this slice rejects an anonymous caller before touching the
    /// repository.</summary>
    [Fact]
    public async Task SocialLink_endpoints_reject_anonymous_caller()
    {
        await using var getCtx = AsAnon();
        var getResult = await getCtx.Sender.Send(new GetMySocialLinksQuery());
        Assert.False(getResult.IsSuccess);
        Assert.Equal("Auth.Unauthorized", getResult.Error.Code);

        await using var addCtx = AsAnon();
        var addResult = await addCtx.Sender.Send(new AddSocialLinkCommand(Name: "Facebook", Link: "fb.com/jsmith"));
        Assert.False(addResult.IsSuccess);
        Assert.Equal("Auth.Unauthorized", addResult.Error.Code);

        await using var updateCtx = AsAnon();
        var updateResult = await updateCtx.Sender.Send(new UpdateSocialLinkCommand(Guid.NewGuid(), Name: null, Link: null));
        Assert.False(updateResult.IsSuccess);
        Assert.Equal("Auth.Unauthorized", updateResult.Error.Code);

        await using var deleteCtx = AsAnon();
        var deleteResult = await deleteCtx.Sender.Send(new DeleteSocialLinkCommand(Guid.NewGuid()));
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
            Email = $"social-{Uid()}@test.local",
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
