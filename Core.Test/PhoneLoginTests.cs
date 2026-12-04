using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Core.Application.Common;
using Core.Application.Common.Features;
using Core.Application.Common.Phone;
using Core.Application.Features.Account.Commands.ConfirmPhoneNumber;
using Core.Application.Features.Account.Commands.SendPhoneVerificationCode;
using Core.Application.Features.Account.Commands.UpdatePhoneNumber;
using Core.Application.Features.Auth.Commands.Register;
using Core.Application.Features.Auth.Queries.Login;
using Core.Application.Features.Settings.Queries.GetAppSettings;
using Core.Application.Features.Users.Commands.DeleteUser;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Phase 6, sign-in by phone number. Only a CONFIRMED number identifies an account, it is unique among confirmed numbers, and it is
/// only an identifier: the password is still required, every failure is the same generic 401 (no account oracle, one hash check),
/// lockout and MFA behave exactly as for email and username, and the MFA number lock (decision #12) keeps working. Nothing here
/// talks to Twilio: codes go through the capturing SMS sender.
/// </summary>
[Collection("Integration")]
public sealed class PhoneLoginTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string Password = "P@ssw0rd1234!";
    private static readonly Regex SixDigits = new(@"\d{6}", RegexOptions.Compiled);

    // ── identifier parsing ─────────────────────────────────────────────────

    /// <summary>Only the international form is a phone identifier: a plus or 00, then a valid number. A bare national number is never guessed.</summary>
    [Theory]
    [InlineData("+9613123456", "+9613123456")]
    [InlineData("  +961 3 123 456 ", "+9613123456")]
    [InlineData("+1 (555) 123-4567", "+15551234567")]
    [InlineData("00961 3123456", "+9613123456")]
    [InlineData("9613123456", null)]
    [InlineData("03123456", null)]
    [InlineData("+abc", null)]
    [InlineData("+12", null)]
    [InlineData("+9613123456789012345", null)]
    [InlineData("someone@example.com", null)]
    [InlineData("maria.k", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Login_identifier_parsing_accepts_only_the_international_form(string? input, string? expected)
    {
        var ok = PhoneNumberRules.TryParseLoginIdentifier(input, out var e164);

        Assert.Equal(expected is not null, ok);
        if (expected is not null) Assert.Equal(expected, e164);
    }

    // ── signing in ─────────────────────────────────────────────────────────

    /// <summary>
    /// A number confirmed through the real flow (code by SMS) becomes a sign-in identifier in every common way of typing it: the
    /// stored value, with spaces, and with 00 instead of the plus. The stored E.164 value is saved on the row at confirmation.
    /// </summary>
    [Fact]
    public async Task A_number_confirmed_through_the_flow_signs_in_with_the_password()
    {
        var (userId, email) = await RegisterAsync();
        var n6 = Random.Shared.Next(100_000, 999_999).ToString();
        var phoneId = await AddPhoneAsync(userId, "+961", "3" + n6, verified: false);

        await ConfirmAsync(userId, email, phoneId);

        await using (var db = SeedDb())
        {
            var phone = await db.PhoneNumbers.SingleAsync(p => p.Id == phoneId);
            Assert.True(phone.IsVerified);
            Assert.Equal("+9613" + n6, phone.NormalizedNumber);
        }
        foreach (var typed in new[] { "+9613" + n6, $"+961 3 {n6[..3]} {n6[3..]}", "00961" + "3" + n6 })
        {
            await using var ctx = AsAnon();
            var result = await ctx.Sender.Send(new LoginQuery(null, Password, typed));
            Assert.True(result.IsSuccess, $"{typed}: {result.Error.Message}");
            Assert.False(string.IsNullOrEmpty(result.Value!.AccessToken));
        }
    }

    /// <summary>The legacy <c>email</c> field of the login body is a plain identifier too, so a phone number works there as well.</summary>
    [Fact]
    public async Task A_phone_number_in_the_legacy_email_field_also_works()
    {
        var (userId, _) = await RegisterAsync();
        var e164 = Unique();
        await AddPhoneAsync(userId, null, e164, verified: true);

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new LoginQuery(e164, Password));

        Assert.True(result.IsSuccess, result.Error.Message);
    }

    /// <summary>A phone number is an identifier only: the password is still required and a wrong one is refused.</summary>
    [Fact]
    public async Task The_password_is_still_required()
    {
        var (userId, _) = await RegisterAsync();
        var e164 = Unique();
        await AddPhoneAsync(userId, null, e164, verified: true);

        await using var wrong = AsAnon();
        var bad = await wrong.Sender.Send(new LoginQuery(null, "Wr0ng!Passw0rd#9", e164));
        await using var empty = AsAnon();
        var none = await empty.Sender.Send(new LoginQuery(null, "", e164));

        Assert.Equal("Auth.InvalidCredentials", bad.Error.Code);
        Assert.False(none.IsSuccess);
        Assert.Equal("Validation.Failed", none.Error.Code);
    }

    /// <summary>An unconfirmed number never identifies anyone, even with the right password.</summary>
    [Fact]
    public async Task An_unconfirmed_number_does_not_sign_in()
    {
        var (userId, _) = await RegisterAsync();
        var e164 = Unique();
        await AddPhoneAsync(userId, null, e164, verified: false);

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new LoginQuery(null, Password, e164));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.InvalidCredentials", result.Error.Code);
    }

    /// <summary>A bare national number is never matched: it is read as a username, so a stored number does not sign in without its country.</summary>
    [Fact]
    public async Task A_number_without_its_country_code_does_not_sign_in()
    {
        var (userId, _) = await RegisterAsync();
        var e164 = Unique();
        await AddPhoneAsync(userId, null, e164, verified: true);

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new LoginQuery(null, Password, e164[2..]));

        Assert.Equal("Auth.InvalidCredentials", result.Error.Code);
    }

    /// <summary>
    /// A digit-only username that happens to look like a 00-prefixed number keeps working: the username wins, and the phone lookup
    /// runs only when there is no such username. A '+' can never be part of a username, so it always means phone.
    /// </summary>
    [Fact]
    public async Task An_existing_username_wins_over_a_double_zero_phone_reading()
    {
        var (phoneOwner, _) = await RegisterAsync();
        var e164 = Unique();
        await AddPhoneAsync(phoneOwner, null, e164, verified: true);
        var (usernameOwner, _) = await RegisterAsync();
        var lookalike = "00" + e164[1..];
        await using (var db = SeedDb())
        {
            var u = await db.Users.SingleAsync(x => x.Id == usernameOwner);
            u.Username = lookalike;
            await db.SaveChangesAsync();
        }

        await using var asUsername = AsAnon();
        var byUsername = await asUsername.Sender.Send(new LoginQuery(null, Password, lookalike));
        await using var asPhone = AsAnon();
        var byPhone = await asPhone.Sender.Send(new LoginQuery(null, Password, e164));

        Assert.True(byUsername.IsSuccess, byUsername.Error.Message);
        Assert.True(byPhone.IsSuccess, byPhone.Error.Message);
        Assert.Equal(usernameOwner, SubjectOf(byUsername.Value!.AccessToken));
        Assert.Equal(phoneOwner, SubjectOf(byPhone.Value!.AccessToken));
    }

    // ── no account oracle ──────────────────────────────────────────────────

    /// <summary>
    /// Every way a phone sign-in can fail answers with the identical 401 (code, message, type) as a wrong password, and spends
    /// exactly one password-hash check, so neither the answer nor the response time says whether the number exists, is confirmed,
    /// or the feature is off.
    /// </summary>
    [Fact]
    public async Task Every_failure_is_the_same_generic_401_with_one_hash_check()
    {
        var (userId, email) = await RegisterAsync();
        var confirmed = Unique();
        var unconfirmed = Unique();
        await AddPhoneAsync(userId, null, confirmed, verified: true);
        await AddPhoneAsync(userId, null, unconfirmed, verified: false);

        await using var reference = AsAnon();
        var expected = (await reference.Sender.Send(new LoginQuery(email, "Wr0ng!Passw0rd#9"))).Error;
        Assert.Equal("Auth.InvalidCredentials", expected.Code);

        var cases = new (string Identifier, string Password)[]
        {
            (confirmed, "Wr0ng!Passw0rd#9"),            // known number, wrong password
            (unconfirmed, Password),                    // real but unconfirmed number
            (Unique(), Password),                       // nobody has it
            ("+12", Password),                          // not a valid number
            ("+" + new string('9', 30), Password),      // far too long
        };
        foreach (var (identifier, password) in cases)
        {
            await using var ctx = AsAnon();
            var result = await ctx.Sender.Send(new LoginQuery(null, password, identifier));

            Assert.False(result.IsSuccess, identifier);
            Assert.Equal(expected.Code, result.Error.Code);
            Assert.Equal(expected.Message, result.Error.Message);
            Assert.Equal(expected.Type, result.Error.Type);
            Assert.Equal(1, PasswordHasherSpy.VerifyCalls);
        }
    }

    /// <summary>With the platform <c>phoneLogin</c> feature off, a confirmed number gets the same generic 401 as an unknown one (nothing says the feature is off).</summary>
    [Fact]
    public async Task Switching_the_feature_off_refuses_phone_sign_in_generically()
    {
        var (userId, email) = await RegisterAsync();
        var e164 = Unique();
        await AddPhoneAsync(userId, null, e164, verified: true);

        try
        {
            await SetPlatformFeatureAsync(FeatureRegistry.Keys.PhoneLogin, false);

            await using var phone = AsAnon();
            var refused = await phone.Sender.Send(new LoginQuery(null, Password, e164));
            Assert.Equal("Auth.InvalidCredentials", refused.Error.Code);
            Assert.Equal("Invalid email or password.", refused.Error.Message);
            Assert.Equal(1, PasswordHasherSpy.VerifyCalls);

            await using var viaEmail = AsAnon();
            var stillWorks = await viaEmail.Sender.Send(new LoginQuery(email, Password));
            Assert.True(stillWorks.IsSuccess, stillWorks.Error.Message);

            await using var settings = AsAnon();
            Assert.False((await settings.Sender.Send(new GetAppSettingsQuery())).Value!.PhoneLogin);
        }
        finally
        {
            await ResetFeatureSwitchesAsync();
        }

        await using var back = AsAnon();
        Assert.True((await back.Sender.Send(new GetAppSettingsQuery())).Value!.PhoneLogin);
        await using var again = AsAnon();
        Assert.True((await again.Sender.Send(new LoginQuery(null, Password, e164))).IsSuccess);
    }

    // ── lockout and MFA ────────────────────────────────────────────────────

    /// <summary>Wrong passwords typed with the phone number count toward the same lockout as email and username, and the lock refuses every identifier generically.</summary>
    [Fact]
    public async Task Wrong_passwords_by_phone_lock_the_account_for_every_identifier()
    {
        var (userId, email) = await RegisterAsync();
        var e164 = Unique();
        await AddPhoneAsync(userId, null, e164, verified: true);

        for (var i = 0; i < User.MaxFailedLogins; i++)
        {
            await using var ctx = AsAnon();
            Assert.Equal("Auth.InvalidCredentials", (await ctx.Sender.Send(new LoginQuery(null, "Wr0ng!Passw0rd#9", e164))).Error.Code);
        }

        await using var byEmail = AsAnon();
        var locked = await byEmail.Sender.Send(new LoginQuery(email, Password));
        await using var byPhone = AsAnon();
        var lockedByPhone = await byPhone.Sender.Send(new LoginQuery(null, Password, e164));

        Assert.Equal("Auth.InvalidCredentials", locked.Error.Code);
        Assert.Equal("Auth.InvalidCredentials", lockedByPhone.Error.Code);
        await using var db = SeedDb();
        Assert.True((await db.Users.SingleAsync(u => u.Id == userId)).LockedUntil > DateTimeOffset.UtcNow);
    }

    /// <summary>An account with a second factor gets the MFA challenge (no tokens) when it signs in by phone, like with email.</summary>
    [Fact]
    public async Task Signing_in_by_phone_does_not_bypass_mfa()
    {
        var (userId, _) = await RegisterAsync();
        var e164 = Unique();
        await AddPhoneAsync(userId, null, e164, verified: true);
        await using (var db = SeedDb())
            await db.MfaSettings.Where(m => m.UserId == userId).ExecuteUpdateAsync(s => s.SetProperty(m => m.IsSmsMfaEnabled, true));

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new LoginQuery(null, Password, e164));

        Assert.True(result.IsSuccess, result.Error.Message);
        Assert.True(result.Value!.RequiresMfa);
        Assert.Equal(string.Empty, result.Value.AccessToken);
        Assert.Contains(MfaChannel.Sms, result.Value.AvailableChannels!);
    }

    /// <summary>
    /// Decision #12 with a number that is also a sign-in identifier: while SMS MFA is on the number it delivers to cannot be changed
    /// or removed, and confirming a second number does not move the MFA number (it stays the oldest confirmed one).
    /// </summary>
    [Fact]
    public async Task The_mfa_number_stays_locked_and_a_second_confirmed_number_does_not_take_it_over()
    {
        var (userId, email) = await RegisterAsync();
        var first = Unique();
        var firstId = await AddPhoneAsync(userId, null, first, verified: true, createdAt: DateTimeOffset.UtcNow.AddDays(-2));
        await using (var db = SeedDb())
            await db.MfaSettings.Where(m => m.UserId == userId).ExecuteUpdateAsync(s => s.SetProperty(m => m.IsSmsMfaEnabled, true));

        await using (var change = As(userId, email))
            Assert.Equal("PhoneNumber.LockedByMfa", (await change.Sender.Send(new UpdatePhoneNumberCommand(firstId, null, null, Unique()))).Error.Code);

        var secondId = await AddPhoneAsync(userId, null, Unique(), verified: false);
        await ConfirmAsync(userId, email, secondId);

        await using var db2 = SeedDb();
        var user = await db2.Users.Include(u => u.PhoneNumbers).Include(u => u.Mfa).SingleAsync(u => u.Id == userId);
        Assert.Equal(first, PhoneNumberRules.GetMfaRecipient(user));
        Assert.True(user.PhoneNumbers.Single(p => p.Id == secondId).IsVerified);
    }

    // ── uniqueness ─────────────────────────────────────────────────────────

    /// <summary>
    /// A number already confirmed on another account cannot be confirmed again: the SMS is sent as usual (so asking for a code says
    /// nothing about the number), the right code is then refused with a clear 409, the second row stays unconfirmed, and the
    /// first account still signs in with it.
    /// </summary>
    [Fact]
    public async Task Confirming_a_number_another_account_already_confirmed_is_refused_with_a_conflict()
    {
        var (ownerId, _) = await RegisterAsync();
        var e164 = Unique();
        await AddPhoneAsync(ownerId, null, e164, verified: true);
        var (otherId, otherEmail) = await RegisterAsync();
        // The same number typed differently: dial code "+1", national part with brackets and a dash.
        var national = e164[2..];
        var otherPhoneId = await AddPhoneAsync(otherId, "+1", $"({national[..3]}) {national[3..6]}-{national[6..]}", verified: false);

        await using var send = As(otherId, otherEmail);
        var sent = await send.Sender.Send(new SendPhoneVerificationCodeCommand(otherPhoneId));
        Assert.True(sent.IsSuccess, sent.Error.Message);
        var code = SixDigits.Match(send.Get<CapturingSmsSender>().LastMessage!).Value;

        await using var confirm = As(otherId, otherEmail);
        var result = await confirm.Sender.Send(new ConfirmPhoneNumberCommand(otherPhoneId, code));

        Assert.False(result.IsSuccess);
        Assert.Equal("Phone.AlreadyConfirmedByAnotherAccount", result.Error.Code);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        await using (var db = SeedDb())
        {
            var phone = await db.PhoneNumbers.SingleAsync(p => p.Id == otherPhoneId);
            Assert.False(phone.IsVerified);
            Assert.Null(phone.NormalizedNumber);
        }
        await using var login = AsAnon();
        var signedIn = await login.Sender.Send(new LoginQuery(null, Password, e164));
        Assert.True(signedIn.IsSuccess, signedIn.Error.Message);
        Assert.Equal(ownerId, SubjectOf(signedIn.Value!.AccessToken));
    }

    /// <summary>The database itself refuses two confirmed rows with one value (the partial unique index); unconfirmed rows are free to repeat.</summary>
    [Fact]
    public async Task The_unique_index_covers_confirmed_numbers_only()
    {
        var (a, _) = await RegisterAsync();
        var (b, _) = await RegisterAsync();
        var e164 = Unique();
        await AddPhoneAsync(a, null, e164, verified: true);

        await AddPhoneAsync(b, null, e164, verified: false);                                   // unconfirmed copy is fine
        await Assert.ThrowsAsync<DbUpdateException>(() => AddPhoneAsync(b, null, e164, verified: true));
    }

    /// <summary>Changing the number clears the confirmation and the stored value, so the old number stops being an identifier at once.</summary>
    [Fact]
    public async Task Changing_the_number_stops_it_signing_in()
    {
        var (userId, email) = await RegisterAsync();
        var e164 = Unique();
        var phoneId = await AddPhoneAsync(userId, null, e164, verified: true);

        await using (var change = As(userId, email))
            Assert.True((await change.Sender.Send(new UpdatePhoneNumberCommand(phoneId, null, null, Unique()))).IsSuccess);

        await using (var db = SeedDb())
        {
            var phone = await db.PhoneNumbers.SingleAsync(p => p.Id == phoneId);
            Assert.False(phone.IsVerified);
            Assert.Null(phone.NormalizedNumber);
        }
        await using var ctx = AsAnon();
        Assert.Equal("Auth.InvalidCredentials", (await ctx.Sender.Send(new LoginQuery(null, Password, e164))).Error.Code);
    }

    /// <summary>
    /// A deleted account gives up its confirmed numbers: it cannot sign in with them, and a living account can then confirm the same
    /// number through the normal flow.
    /// </summary>
    [Fact]
    public async Task A_deleted_account_releases_its_confirmed_number()
    {
        var (victimId, _) = await RegisterAsync();
        var e164 = Unique();
        await AddPhoneAsync(victimId, null, e164, verified: true);
        var adminId = Guid.NewGuid();
        var adminEmail = $"pl-admin-{Uid()}@test.local";
        await using (var seed = SeedDb())
        {
            seed.Users.Add(new User
            {
                Id = adminId, Email = adminEmail, FirstName = "Platform", PasswordHash = "x", IsActive = true, EmailVerified = true,
                IsPlatformAdmin = true, Mfa = new MfaSettings { UserId = adminId }, Notifications = new NotificationSettings { UserId = adminId },
            });
            await seed.SaveChangesAsync();
        }

        await using (var del = As(adminId, adminEmail))
            Assert.True((await del.Sender.Send(new DeleteUserCommand(victimId))).IsSuccess);

        await using (var db = SeedDb())
        {
            var phone = await db.PhoneNumbers.SingleAsync(p => p.UserId == victimId);
            Assert.False(phone.IsVerified);
            Assert.Null(phone.NormalizedNumber);
        }
        await using var login = AsAnon();
        Assert.Equal("Auth.InvalidCredentials", (await login.Sender.Send(new LoginQuery(null, Password, e164))).Error.Code);

        var (heirId, heirEmail) = await RegisterAsync();
        var heirPhone = await AddPhoneAsync(heirId, null, e164, verified: false);
        await ConfirmAsync(heirId, heirEmail, heirPhone);
        await using var heirLogin = AsAnon();
        Assert.True((await heirLogin.Sender.Send(new LoginQuery(null, Password, e164))).IsSuccess);
    }

    // ── helpers ────────────────────────────────────────────────────────────

    private static Guid SubjectOf(string accessToken) =>
        Guid.Parse(new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().ReadJwtToken(accessToken).Subject);

    /// <summary>A fresh E.164 number: the tests share one database and a confirmed number is unique across accounts.</summary>
    private static string Unique() => "+1555" + Random.Shared.Next(1_000_000, 9_999_999);

    private async Task<(Guid Id, string Email)> RegisterAsync()
    {
        var email = $"phonelogin-{Uid()}@test.local";
        await using var ctx = AsAnon();
        var registered = await ctx.Sender.Send(new RegisterCommand(email, Password, "Phone", "Login"));
        Assert.True(registered.IsSuccess, registered.Error.Message);
        await using var db = SeedDb();
        var id = (await db.Users.SingleAsync(u => u.Email == email)).Id;
        return (id, email);
    }

    /// <summary>Adds a number to the user; a confirmed one also gets its E.164 value, as the confirmation flow would store it.</summary>
    private async Task<Guid> AddPhoneAsync(Guid userId, string? dialCode, string number, bool verified, DateTimeOffset? createdAt = null)
    {
        var id = Guid.NewGuid();
        await using var db = SeedDb();
        Core.Application.Common.Notifications.WhatsAppAddress.TryNormalize(dialCode, number, out var e164);
        db.PhoneNumbers.Add(new PhoneNumber
        {
            Id = id, UserId = userId, DialCode = dialCode, Number = number, IsVerified = verified,
            VerifiedAt = verified ? DateTimeOffset.UtcNow : null, NormalizedNumber = verified ? e164 : null,
            CreatedAt = createdAt ?? DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return id;
    }

    /// <summary>Runs the real flow: send the code through the capturing SMS sender, read it, confirm it.</summary>
    private async Task ConfirmAsync(Guid userId, string email, Guid phoneId)
    {
        string code;
        await using (var send = As(userId, email))
        {
            var sent = await send.Sender.Send(new SendPhoneVerificationCodeCommand(phoneId));
            Assert.True(sent.IsSuccess, sent.Error.Message);
            code = SixDigits.Match(send.Get<CapturingSmsSender>().LastMessage!).Value;
        }
        await using var confirm = As(userId, email);
        var result = await confirm.Sender.Send(new ConfirmPhoneNumberCommand(phoneId, code));
        Assert.True(result.IsSuccess, result.Error.Message);
    }
}
