using Core.Application.Features.Auth.Queries.Login;
using Core.Domain.Identity;
using Core.Infrastructure.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Sign-in must not reveal whether an identifier exists through response time: every failure
/// path runs exactly one password-hash verification (against a dummy hash when there is no
/// account). Asserted by counting verifications, never by wall-clock time.
/// </summary>
[Collection("Integration")]
public sealed class LoginTimingTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string Password = "Str0ng!Passw0rd#1";

    private async Task<User> SeedAsync(bool isActive = true, bool isDeleted = false)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id,
            Email = $"timing-{Uid()}@test.local",
            PasswordHash = new PasswordHasher().HashPassword(Password),
            IsActive = isActive,
            IsDeleted = isDeleted,
            Mfa = new MfaSettings { UserId = id },
            Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    [Fact]
    public async Task Unknown_email_runs_one_hash_check()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new LoginQuery($"nobody-{Uid()}@test.local", Password));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.InvalidCredentials", result.Error.Code);
        Assert.Equal(1, PasswordHasherSpy.VerifyCalls);
    }

    [Fact]
    public async Task Unknown_username_runs_one_hash_check()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new LoginQuery(null, Password, $"nobody{Uid()}"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.InvalidCredentials", result.Error.Code);
        Assert.Equal(1, PasswordHasherSpy.VerifyCalls);
    }

    [Fact]
    public async Task Deleted_account_runs_one_hash_check_and_stays_generic()
    {
        var user = await SeedAsync(isActive: false, isDeleted: true);

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new LoginQuery(user.Email, Password));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.InvalidCredentials", result.Error.Code);
        Assert.Equal(1, PasswordHasherSpy.VerifyCalls);
    }

    [Fact]
    public async Task Wrong_password_runs_one_hash_check()
    {
        var user = await SeedAsync();

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new LoginQuery(user.Email, "Wr0ng!Passw0rd#9"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.InvalidCredentials", result.Error.Code);
        Assert.Equal(1, PasswordHasherSpy.VerifyCalls);
    }

    [Fact]
    public async Task Deactivated_account_with_correct_password_runs_one_hash_check_and_gets_the_message()
    {
        var user = await SeedAsync(isActive: false);

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new LoginQuery(user.Email, Password));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.AccountDeactivated", result.Error.Code);
        Assert.Equal(1, PasswordHasherSpy.VerifyCalls);
    }

    [Fact]
    public async Task Deactivated_account_with_wrong_password_stays_generic()
    {
        var user = await SeedAsync(isActive: false);

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new LoginQuery(user.Email, "Wr0ng!Passw0rd#9"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.InvalidCredentials", result.Error.Code);
        Assert.Equal(1, PasswordHasherSpy.VerifyCalls);
    }
}
