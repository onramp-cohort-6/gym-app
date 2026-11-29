using Core.Application.Common;
using Core.Application.Features.Account.Commands.ChangeInitialCredentials;
using Core.Application.Features.Account.Commands.UpdateMySecurity;
using Core.Application.Features.Auth.Commands.Register;
using Core.Application.Features.Auth.Queries.Login;
using Core.Application.Features.Profile.Commands.ChangePassword;
using Core.Application.Features.Users.Commands.CreateUser;
using Core.Application.Features.Users.Commands.ResetPassword;
using Core.Application.Features.Workspaces.Commands.AcceptWorkspaceInvite;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Tests for the FluentValidation pipeline (<c>ValidationBehavior</c>).
///
/// Every command / query that has a validator is checked here.  When validation
/// fails the pipeline short-circuits before reaching the handler and returns a
/// <see cref="Result"/> with:
///   - <c>IsSuccess = false</c>
///   - <c>Error.Code = "Validation.Failed"</c>
///   - <c>Error.Type = ErrorType.Validation</c>
///   - <c>Error.FieldErrors</c> keyed by property name
///
/// No database writes occur in most of these tests — validation is rejected before
/// the handler runs.  The integration container is still required because the DI
/// stack (including <c>IOptions&lt;PasswordPolicyOptions&gt;</c>) must be resolved.
/// </summary>
[Collection("Integration")]
public sealed class ValidationTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    // ── RegisterCommand — email ───────────────────────────────────────────────

    /// <summary>
    /// <c>RegisterCommandValidator</c> applies an <c>EmailAddress()</c> rule to the
    /// <c>Email</c> field. An empty string, a plain word, a string starting with <c>@</c>,
    /// and a string ending with <c>@</c> are all structurally invalid addresses and must
    /// all produce a validation failure with a field error keyed on <c>Email</c>.
    /// None of these inputs reaches the handler or the database.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    [InlineData("@domain.com")]
    [InlineData("user@")]
    public async Task Register_invalid_email_returns_validation_error_on_Email(string email)
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new RegisterCommand(email, "P@ssw0rd1234!", "User", null));

        AssertValidationFailure(result, "Email");
    }

    // ── RegisterCommand — password policy ─────────────────────────────────────

    /// <summary>
    /// The password policy (configured via <c>PasswordPolicyOptions</c>) requires a minimum
    /// length, uppercase letter, lowercase letter, digit, and special character.
    /// Each case in this theory violates exactly one rule:
    /// - <c>"A1!aa"</c>    — too short (5 chars, minimum is 12).
    /// - <c>"p@ssw0rd1234!"</c> — no uppercase letter.
    /// - <c>"P@SSW0RD1234!"</c> — no lowercase letter.
    /// - <c>"P@ssword!"</c>  — no digit.
    /// - <c>"Passw0rdA"</c>  — no special character.
    /// All must fail on <c>Password</c> and, for the named cases, the error message must
    /// contain a keyword describing the failing rule.
    /// </summary>
    [Theory]
    [InlineData("A1!aa",       null)]           // too short (< 12 chars)
    [InlineData("Aa1!aaaaaaa", "at least 12")]  // 11 characters: one short of the minimum
    [InlineData("p@ssw0rd1234!",  "uppercase")]    // missing uppercase
    [InlineData("P@SSW0RD1234!",  "lowercase")]    // missing lowercase
    [InlineData("P@ssword!",   "digit")]        // missing digit
    [InlineData("Passw0rdA",   "special")]      // missing special character
    public async Task Register_invalid_password_returns_validation_error_on_Password(
        string password, string? expectedKeyword)
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(
            new RegisterCommand($"{Uid()}@test.local", password, "User", null));

        AssertValidationFailure(result, "Password");

        if (expectedKeyword is not null)
            Assert.Contains(
                result.Error.FieldErrors!["Password"],
                msg => msg.Contains(expectedKeyword, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// FluentValidation collects all failures across all rules before returning.
    /// When both <c>Email</c> and <c>Password</c> are empty, the response must include
    /// field errors for both fields simultaneously in a single <c>Validation.Failed</c> result.
    /// </summary>
    [Fact]
    public async Task Register_both_email_and_password_invalid_returns_errors_for_both_fields()
    {
        await using var ctx = AsAnon();
        // Empty email + empty password — both fields fail simultaneously
        var result = await ctx.Sender.Send(new RegisterCommand("", "", "User", null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Validation.Failed", result.Error.Code);
        Assert.NotNull(result.Error.FieldErrors);
        Assert.True(result.Error.FieldErrors.ContainsKey("Email"));
        Assert.True(result.Error.FieldErrors.ContainsKey("Password"));
    }

    // ── LoginQuery ────────────────────────────────────────────────────────────

    /// <summary>
    /// <c>LoginQueryValidator</c> requires a non-empty, sane-length identifier (S4a: the field is
    /// an email OR a username, so the email format is no longer enforced). An empty or oversized
    /// value produces a field error on <c>Email</c> before the handler looks up the user.
    /// </summary>
    [Theory]
    [InlineData("",                          "Email")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "Email")]
    public async Task Login_invalid_email_returns_validation_error(string email, string expectedField)
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new LoginQuery(email, "P@ssw0rd1234!"));

        AssertValidationFailure(result, expectedField);
    }

    /// <summary>A plain word is now a username candidate, not an invalid email: it passes
    /// validation and fails as the generic 401 like any unknown identifier.</summary>
    [Fact]
    public async Task Login_plain_word_identifier_is_not_a_validation_error()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new LoginQuery("not-an-email", "P@ssw0rd1234!"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.InvalidCredentials", result.Error.Code);
    }

    /// <summary>
    /// The <c>Password</c> field on <c>LoginQueryValidator</c> has a <c>NotEmpty()</c> rule.
    /// Submitting an empty password must fail validation before the handler runs,
    /// returning a field error on <c>Password</c>. No credential check is performed.
    /// </summary>
    [Fact]
    public async Task Login_empty_password_returns_validation_error_on_Password()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new LoginQuery($"{Uid()}@test.local", ""));

        AssertValidationFailure(result, "Password");
    }

    // ── CreateUserCommand ─────────────────────────────────────────────────────

    /// <summary>
    /// <c>CreateUserCommandValidator</c> mirrors the same email address rules as the
    /// register validator. An empty string and a malformed address both fail the
    /// <c>EmailAddress()</c> rule, producing a field error on <c>Email</c>
    /// before the handler checks workspace scope or creates the user.
    /// </summary>
    [Theory]
    [InlineData("",            "P@ssw0rd1234!", "Email")]
    [InlineData("not-an-email","P@ssw0rd1234!", "Email")]
    public async Task CreateUser_invalid_email_returns_validation_error(
        string email, string password, string expectedField)
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(
            new CreateUserCommand(email, password, "Name", null, UserRoleId, null));

        AssertValidationFailure(result, expectedField);
    }

    /// <summary>
    /// <c>CreateUserCommandValidator</c> requires a non-empty <c>RoleId</c>.
    /// <c>Guid.Empty</c> fails the <c>NotEmpty()</c> rule and must produce a field error
    /// on <c>RoleId</c> without any database interaction. This prevents creating users
    /// with an unset role reference.
    /// </summary>
    [Fact]
    public async Task CreateUser_empty_roleId_returns_validation_error_on_RoleId()
    {
        // Guid.Empty fails the NotEmpty() rule on RoleId
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(
            new CreateUserCommand($"{Uid()}@test.local", "P@ssw0rd1234!", "Name", null, Guid.Empty, null));

        AssertValidationFailure(result, "RoleId");
    }

    /// <summary>
    /// The same password complexity rules that apply to registration also apply to
    /// admin-created users. A three-character password (<c>"A1!"</c>) is below the
    /// minimum length and must fail with a field error on <c>Password</c>,
    /// preventing weak passwords from being set on behalf of users.
    /// </summary>
    [Fact]
    public async Task CreateUser_password_too_short_returns_validation_error_on_Password()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(
            new CreateUserCommand($"{Uid()}@test.local", "A1!", "Name", null, UserRoleId, null));

        AssertValidationFailure(result, "Password");
    }

    // ── Password policy — one named failure per broken rule ──────────────────
    //
    // Every entry point that takes a new password must name each broken rule with a
    // stable machine code (Password.TooShort / .NoUppercase / .NoLowercase / .NoDigit /
    // .NoSpecial) so clients can translate them, followed by a human-readable message.
    // Each InlineData value violates exactly one rule.

    [Theory]
    [InlineData("A1!aa",      "Password.TooShort")]
    [InlineData("p@ssw0rd1234!", "Password.NoUppercase")]
    [InlineData("P@SSW0RD1234!", "Password.NoLowercase")]
    [InlineData("P@ssword!",  "Password.NoDigit")]
    [InlineData("Passw0rdA",  "Password.NoSpecial")]
    public async Task Register_password_names_each_broken_rule(string password, string expectedCode)
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(
            new RegisterCommand($"{Uid()}@test.local", password, "User", null));

        AssertPasswordRuleViolation(result, "Password", expectedCode);
    }

    [Theory]
    [InlineData("A1!aa",      "Password.TooShort")]
    [InlineData("p@ssw0rd1234!", "Password.NoUppercase")]
    [InlineData("P@SSW0RD1234!", "Password.NoLowercase")]
    [InlineData("P@ssword!",  "Password.NoDigit")]
    [InlineData("Passw0rdA",  "Password.NoSpecial")]
    public async Task CreateUser_password_names_each_broken_rule(string password, string expectedCode)
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(
            new CreateUserCommand($"{Uid()}@test.local", password, "Name", null, UserRoleId, null));

        AssertPasswordRuleViolation(result, "Password", expectedCode);
    }

    [Theory]
    [InlineData("A1!aa",      "Password.TooShort")]
    [InlineData("p@ssw0rd1234!", "Password.NoUppercase")]
    [InlineData("P@SSW0RD1234!", "Password.NoLowercase")]
    [InlineData("P@ssword!",  "Password.NoDigit")]
    [InlineData("Passw0rdA",  "Password.NoSpecial")]
    public async Task ResetPassword_password_names_each_broken_rule(string password, string expectedCode)
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new ResetPasswordCommand(Guid.NewGuid(), password));

        AssertPasswordRuleViolation(result, "NewPassword", expectedCode);
    }

    [Theory]
    [InlineData("A1!aa",      "Password.TooShort")]
    [InlineData("p@ssw0rd1234!", "Password.NoUppercase")]
    [InlineData("P@SSW0RD1234!", "Password.NoLowercase")]
    [InlineData("P@ssword!",  "Password.NoDigit")]
    [InlineData("Passw0rdA",  "Password.NoSpecial")]
    public async Task ChangeInitialCredentials_password_names_each_broken_rule(string password, string expectedCode)
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new ChangeInitialCredentialsCommand(
            $"rotated-{Uid()}@test.local", $"user-{Uid()}", "Curr3nt!Pw", password));

        AssertPasswordRuleViolation(result, "NewPassword", expectedCode);
    }

    [Theory]
    [InlineData("A1!aa",      "Password.TooShort")]
    [InlineData("p@ssw0rd1234!", "Password.NoUppercase")]
    [InlineData("P@SSW0RD1234!", "Password.NoLowercase")]
    [InlineData("P@ssword!",  "Password.NoDigit")]
    [InlineData("Passw0rdA",  "Password.NoSpecial")]
    public async Task UpdateMySecurity_password_names_each_broken_rule(string password, string expectedCode)
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(
            new UpdateMySecurityCommand("Curr3nt!Pw", password, password));

        AssertPasswordRuleViolation(result, "NewPassword", expectedCode);
    }

    [Theory]
    [InlineData("A1!aa",      "Password.TooShort")]
    [InlineData("p@ssw0rd1234!", "Password.NoUppercase")]
    [InlineData("P@SSW0RD1234!", "Password.NoLowercase")]
    [InlineData("P@ssword!",  "Password.NoDigit")]
    [InlineData("Passw0rdA",  "Password.NoSpecial")]
    public async Task ChangePassword_password_names_each_broken_rule(string password, string expectedCode)
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(
            new ChangePasswordCommand("Curr3nt!Pw", password));

        AssertPasswordRuleViolation(result, "NewPassword", expectedCode);
    }

    [Theory]
    [InlineData("A1!aa",      "Password.TooShort")]
    [InlineData("p@ssw0rd1234!", "Password.NoUppercase")]
    [InlineData("P@SSW0RD1234!", "Password.NoLowercase")]
    [InlineData("P@ssword!",  "Password.NoDigit")]
    [InlineData("Passw0rdA",  "Password.NoSpecial")]
    public async Task AcceptWorkspaceInvite_password_names_each_broken_rule(string password, string expectedCode)
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(
            new AcceptWorkspaceInviteCommand($"tok-{Uid()}", "First", "Last", password));

        AssertPasswordRuleViolation(result, "Password", expectedCode);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static void AssertPasswordRuleViolation(Result result, string fieldName, string expectedCode)
    {
        Assert.False(result.IsSuccess, "Expected validation failure but the command succeeded.");
        Assert.Equal("Validation.Failed", result.Error.Code);
        Assert.NotNull(result.Error.FieldErrors);
        Assert.True(
            result.Error.FieldErrors.TryGetValue(fieldName, out var messages),
            $"Expected field error on '{fieldName}'. Actual keys: {string.Join(", ", result.Error.FieldErrors.Keys)}");
        Assert.Contains(
            messages!,
            msg => msg.Contains(expectedCode, StringComparison.Ordinal));
    }

    private static void AssertPasswordRuleViolation<T>(Result<T> result, string fieldName, string expectedCode)
    {
        Assert.False(result.IsSuccess, "Expected validation failure but the command succeeded.");
        Assert.Equal("Validation.Failed", result.Error.Code);
        Assert.NotNull(result.Error.FieldErrors);
        Assert.True(
            result.Error.FieldErrors.TryGetValue(fieldName, out var messages),
            $"Expected field error on '{fieldName}'. Actual keys: {string.Join(", ", result.Error.FieldErrors.Keys)}");
        Assert.Contains(
            messages!,
            msg => msg.Contains(expectedCode, StringComparison.Ordinal));
    }

    private static void AssertValidationFailure<T>(Result<T> result, string fieldName)
    {
        Assert.False(result.IsSuccess, "Expected validation failure but the command succeeded.");
        Assert.Equal("Validation.Failed", result.Error.Code);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.NotNull(result.Error.FieldErrors);
        Assert.True(
            result.Error.FieldErrors.ContainsKey(fieldName),
            $"Expected field error on '{fieldName}'. Actual keys: {string.Join(", ", result.Error.FieldErrors.Keys)}");
    }

    private static void AssertValidationFailure(Result result, string fieldName)
    {
        Assert.False(result.IsSuccess, "Expected validation failure but the command succeeded.");
        Assert.Equal("Validation.Failed", result.Error.Code);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.NotNull(result.Error.FieldErrors);
        Assert.True(
            result.Error.FieldErrors.ContainsKey(fieldName),
            $"Expected field error on '{fieldName}'. Actual keys: {string.Join(", ", result.Error.FieldErrors.Keys)}");
    }
}
