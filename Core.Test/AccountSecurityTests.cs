using Core.Application.Features.Account.Commands.UpdateMySecurity;
using Core.Application.Features.Auth.Commands.Register;
using Core.Application.Features.Auth.Queries.Login;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

[Collection("Integration")]
public sealed class AccountSecurityTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    [Fact]
    public async Task UpdateMySecurity_with_wrong_current_password_returns_failure()
    {
        var email = $"sec-{Uid()}@test.local";
        await using var regCtx = AsAnon();
        var reg = await regCtx.Sender.Send(new RegisterCommand(email, "P@ssw0rd1234!", "Sec User", null));
        Assert.True(reg.IsSuccess);
        await MarkEmailVerifiedAsync(reg.Value!);

        await using var ctx = As(reg.Value!, email);
        var result = await ctx.Sender.Send(new UpdateMySecurityCommand(
            CurrentPassword: "WrongPassword1!",
            NewPassword: "NewP@ssw0rd2!",
            ConfirmNewPassword: "NewP@ssw0rd2!"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.InvalidCredentials", result.Error.Code);
    }

    [Fact]
    public async Task UpdateMySecurity_with_mismatched_new_passwords_returns_validation_error()
    {
        var email = $"sec-{Uid()}@test.local";
        await using var regCtx = AsAnon();
        var reg = await regCtx.Sender.Send(new RegisterCommand(email, "P@ssw0rd1234!", "Sec User", null));
        Assert.True(reg.IsSuccess);
        await MarkEmailVerifiedAsync(reg.Value!);

        await using var ctx = As(reg.Value!, email);
        var result = await ctx.Sender.Send(new UpdateMySecurityCommand(
            CurrentPassword: "P@ssw0rd1234!",
            NewPassword: "NewP@ssw0rd2!",
            ConfirmNewPassword: "DifferentP@ss3!"));

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task UpdateMySecurity_with_valid_data_succeeds_and_new_password_works()
    {
        var email = $"sec-{Uid()}@test.local";
        await using var regCtx = AsAnon();
        var reg = await regCtx.Sender.Send(new RegisterCommand(email, "P@ssw0rd1234!", "Sec User", null));
        Assert.True(reg.IsSuccess);
        await MarkEmailVerifiedAsync(reg.Value!);

        await using var secCtx = As(reg.Value!, email);
        var update = await secCtx.Sender.Send(new UpdateMySecurityCommand(
            CurrentPassword: "P@ssw0rd1234!",
            NewPassword: "NewP@ssw0rd2!",
            ConfirmNewPassword: "NewP@ssw0rd2!"));

        Assert.True(update.IsSuccess, update.Error.Message);

        await using var loginCtx = AsAnon();
        var login = await loginCtx.Sender.Send(new LoginQuery(email, "NewP@ssw0rd2!"));
        Assert.True(login.IsSuccess);
        Assert.NotEmpty(login.Value!.AccessToken);
    }

    [Fact]
    public async Task UpdateMySecurity_anonymous_returns_unauthorized()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new UpdateMySecurityCommand(
            CurrentPassword: "P@ssw0rd1234!",
            NewPassword: "NewP@ssw0rd2!",
            ConfirmNewPassword: "NewP@ssw0rd2!"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    private async Task MarkEmailVerifiedAsync(Guid userId)
    {
        await using var db = SeedDb();
        db.Users.Single(u => u.Id == userId).EmailVerified = true;
        await db.SaveChangesAsync();
    }
}
