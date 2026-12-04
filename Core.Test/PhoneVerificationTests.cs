using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Core.Application.Features.Account.Commands.ConfirmPhoneNumber;
using Core.Application.Features.Account.Commands.DeletePhoneNumber;
using Core.Application.Features.Account.Commands.EnableMfa;
using Core.Application.Features.Account.Commands.SendPhoneVerificationCode;
using Core.Application.Features.Account.Commands.UpdateMyProfile;
using Core.Application.Features.Account.Commands.UpdatePhoneNumber;
using Core.Application.Features.Account.Queries.GetMyMfaStatus;
using Core.Application.Features.Account.Queries.GetMyPhoneNumbers;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Phase 6: confirming a phone number with an SMS code (hashed code, expiry, cooldown, hourly cap, burn after five wrong guesses),
/// the SMS capability gate, and the rules that follow from a number being confirmed or not: only a confirmed number can serve SMS or
/// WhatsApp MFA, and while one of those channels is on, its number is locked (decision #12). Sending goes through the capturing
/// <see cref="CapturingSmsSender"/>; nothing here talks to Twilio.
/// </summary>
[Collection("Integration")]
public sealed class PhoneVerificationTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly Regex SixDigits = new(@"\d{6}", RegexOptions.Compiled);

    // ── gate ───────────────────────────────────────────────────────────────

    /// <summary>With the SMS service inactive (the shipped Logging default) both endpoints answer 403 Feature.Disabled and no text is sent.</summary>
    [Fact]
    public async Task Send_and_confirm_are_refused_with_Feature_Disabled_while_sms_is_inactive()
    {
        var (userId, email, phoneId) = await SeedAsync();

        await using var ctx = AsWithInactiveServices(userId, email);
        var send = await ctx.Sender.Send(new SendPhoneVerificationCodeCommand(phoneId));
        var confirm = await ctx.Sender.Send(new ConfirmPhoneNumberCommand(phoneId, "123456"));

        Assert.Equal("Feature.Disabled", send.Error.Code);
        Assert.Equal("Feature.Disabled", confirm.Error.Code);
        Assert.Null(ctx.Get<CapturingSmsSender>().LastToPhoneNumber);
        await using var db = SeedDb();
        Assert.Equal(0, await db.PhoneVerificationCodes.CountAsync(c => c.UserId == userId));
    }

    // ── issuing and confirming ─────────────────────────────────────────────

    /// <summary>The code goes to the E.164 form of the number (dial code and national number combined) and only its hash is stored.</summary>
    [Fact]
    public async Task Send_texts_a_six_digit_code_to_the_e164_number_and_stores_only_a_hash()
    {
        var (userId, email, phoneId) = await SeedAsync(dialCode: "+961", number: "03 123 456");

        await using var ctx = As(userId, email);
        var send = await ctx.Sender.Send(new SendPhoneVerificationCodeCommand(phoneId));

        Assert.True(send.IsSuccess, send.Error.Message);
        var sms = ctx.Get<CapturingSmsSender>();
        Assert.Equal("+9613123456", sms.LastToPhoneNumber);
        var code = ExtractCode(sms.LastMessage!);
        await using var db = SeedDb();
        var row = await db.PhoneVerificationCodes.SingleAsync(c => c.PhoneNumberId == phoneId);
        Assert.NotEqual(code, row.CodeHash);
        Assert.DoesNotContain(code, row.CodeHash);
        Assert.True(row.ExpiresAt > DateTimeOffset.UtcNow.AddMinutes(9) && row.ExpiresAt <= DateTimeOffset.UtcNow.AddMinutes(10));
    }

    /// <summary>The right code confirms the number, stamps the time, is written to the activity log, and cannot be reused after a change.</summary>
    [Fact]
    public async Task Confirm_with_the_right_code_marks_the_number_verified()
    {
        var (userId, email, phoneId) = await SeedAsync();
        var code = await SendAndGetCodeAsync(userId, email, phoneId);

        await using var ctx = As(userId, email);
        var confirm = await ctx.Sender.Send(new ConfirmPhoneNumberCommand(phoneId, code));

        Assert.True(confirm.IsSuccess, confirm.Error.Message);
        await using var db = SeedDb();
        var phone = await db.PhoneNumbers.SingleAsync(p => p.Id == phoneId);
        Assert.True(phone.IsVerified);
        Assert.NotNull(phone.VerifiedAt);
        Assert.True((await db.PhoneVerificationCodes.SingleAsync(c => c.PhoneNumberId == phoneId)).IsConsumed);
        Assert.True(await db.ActivityLogs.AnyAsync(a => a.Action == "PhoneVerified" && a.EntityId == userId));

        await using var list = As(userId, email);
        var numbers = await list.Sender.Send(new GetMyPhoneNumbersQuery());
        Assert.True(Assert.Single(numbers.Value!).IsVerified);
    }

    /// <summary>Confirming a number that is already confirmed is a quiet success; asking for another code for it is a conflict.</summary>
    [Fact]
    public async Task An_already_confirmed_number_confirms_again_but_gets_no_new_code()
    {
        var (userId, email, phoneId) = await SeedAsync(verified: true);

        await using var ctx = As(userId, email);
        Assert.True((await ctx.Sender.Send(new ConfirmPhoneNumberCommand(phoneId, "000000"))).IsSuccess);
        var send = await ctx.Sender.Send(new SendPhoneVerificationCodeCommand(phoneId));

        Assert.Equal("Phone.AlreadyVerified", send.Error.Code);
        Assert.Null(ctx.Get<CapturingSmsSender>().LastToPhoneNumber);
    }

    /// <summary>A wrong code is refused with the generic error; the fifth wrong guess burns the code so even the right one no longer works.</summary>
    [Fact]
    public async Task Five_wrong_guesses_burn_the_code()
    {
        var (userId, email, phoneId) = await SeedAsync();
        var code = await SendAndGetCodeAsync(userId, email, phoneId);
        var wrong = code == "000000" ? "111111" : "000000";

        for (var i = 0; i < 5; i++)
        {
            await using var ctx = As(userId, email);
            var bad = await ctx.Sender.Send(new ConfirmPhoneNumberCommand(phoneId, wrong));
            Assert.Equal("Phone.InvalidCode", bad.Error.Code);
        }

        await using var late = As(userId, email);
        var tooLate = await late.Sender.Send(new ConfirmPhoneNumberCommand(phoneId, code));
        Assert.Equal("Phone.InvalidCode", tooLate.Error.Code);
        await using var db = SeedDb();
        var row = await db.PhoneVerificationCodes.SingleAsync(c => c.PhoneNumberId == phoneId);
        Assert.Equal(PhoneVerificationCode.MaxCodeAttempts, row.FailedAttempts);
        Assert.False((await db.PhoneNumbers.SingleAsync(p => p.Id == phoneId)).IsVerified);
    }

    /// <summary>A code past its expiry is refused, as is a number that never asked for one.</summary>
    [Fact]
    public async Task An_expired_or_missing_code_is_refused()
    {
        var (userId, email, phoneId) = await SeedAsync();
        await using (var none = As(userId, email))
            Assert.Equal("Phone.InvalidCode", (await none.Sender.Send(new ConfirmPhoneNumberCommand(phoneId, "123456"))).Error.Code);

        var code = await SendAndGetCodeAsync(userId, email, phoneId);
        await using (var db = SeedDb())
            await db.PhoneVerificationCodes.Where(c => c.PhoneNumberId == phoneId)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.ExpiresAt, DateTimeOffset.UtcNow.AddMinutes(-1)));

        await using var ctx = As(userId, email);
        Assert.Equal("Phone.InvalidCode", (await ctx.Sender.Send(new ConfirmPhoneNumberCommand(phoneId, code))).Error.Code);
    }

    /// <summary>The code must be exactly six digits; anything else fails validation before any lookup.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("12345")]
    [InlineData("1234567")]
    [InlineData("12a456")]
    public async Task A_malformed_code_fails_validation(string code)
    {
        var (userId, email, phoneId) = await SeedAsync();

        await using var ctx = As(userId, email);
        var result = await ctx.Sender.Send(new ConfirmPhoneNumberCommand(phoneId, code));

        Assert.False(result.IsSuccess);
        Assert.Equal("Validation.Failed", result.Error.Code);
    }

    // ── limits ─────────────────────────────────────────────────────────────

    /// <summary>A second code inside the SMS cooldown is refused and sends nothing.</summary>
    [Fact]
    public async Task A_second_code_inside_the_cooldown_is_refused()
    {
        var (userId, email, phoneId) = await SeedAsync();
        await SendAndGetCodeAsync(userId, email, phoneId);

        await using var ctx = As(userId, email);
        var again = await ctx.Sender.Send(new SendPhoneVerificationCodeCommand(phoneId));

        Assert.Equal("Phone.ResendTooSoon", again.Error.Code);
        Assert.Null(ctx.Get<CapturingSmsSender>().LastToPhoneNumber);
    }

    /// <summary>After the cooldown a new code retires the previous one: only the newest code confirms.</summary>
    [Fact]
    public async Task A_new_code_retires_the_previous_one()
    {
        var (userId, email, phoneId) = await SeedAsync();
        var first = await SendAndGetCodeAsync(userId, email, phoneId);
        await BackdateCodesAsync(phoneId);
        string second;
        do second = await SendAndGetCodeAsync(userId, email, phoneId); while (second == first);   // a 1-in-a-million tie would make this test meaningless

        await using var old = As(userId, email);
        Assert.Equal("Phone.InvalidCode", (await old.Sender.Send(new ConfirmPhoneNumberCommand(phoneId, first))).Error.Code);
        await using var current = As(userId, email);
        Assert.True((await current.Sender.Send(new ConfirmPhoneNumberCommand(phoneId, second))).IsSuccess);
    }

    /// <summary>More codes in the last hour than the configured cap (default 10, counted over all the user's numbers) are refused.</summary>
    [Fact]
    public async Task The_hourly_cap_is_enforced_across_the_users_numbers()
    {
        var (userId, email, phoneId) = await SeedAsync();
        await using (var db = SeedDb())
        {
            for (var i = 0; i < 10; i++)
                db.PhoneVerificationCodes.Add(new PhoneVerificationCode
                {
                    Id = Guid.NewGuid(), PhoneNumberId = phoneId, UserId = userId, CodeHash = $"h{i}-{Uid()}",
                    ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-30), ConsumedAt = DateTimeOffset.UtcNow.AddMinutes(-30),
                    CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-5),
                });
            await db.SaveChangesAsync();
        }

        await using var ctx = As(userId, email);
        var result = await ctx.Sender.Send(new SendPhoneVerificationCodeCommand(phoneId));

        Assert.Equal("Phone.TooManyCodes", result.Error.Code);
        Assert.Null(ctx.Get<CapturingSmsSender>().LastToPhoneNumber);
    }

    // ── ownership and format ───────────────────────────────────────────────

    /// <summary>Another user's number is simply not found, for both send and confirm.</summary>
    [Fact]
    public async Task Another_users_number_is_not_found()
    {
        var (_, _, victimPhone) = await SeedAsync();
        var (attackerId, attackerEmail, _) = await SeedAsync();

        await using var ctx = As(attackerId, attackerEmail);
        Assert.Equal("PhoneNumber.NotFound", (await ctx.Sender.Send(new SendPhoneVerificationCodeCommand(victimPhone))).Error.Code);
        Assert.Equal("PhoneNumber.NotFound", (await ctx.Sender.Send(new ConfirmPhoneNumberCommand(victimPhone, "123456"))).Error.Code);
        Assert.Null(ctx.Get<CapturingSmsSender>().LastToPhoneNumber);
    }

    /// <summary>A number without a country code cannot be made international, so no text is sent (no country is ever guessed).</summary>
    [Fact]
    public async Task A_number_without_a_country_code_is_refused_without_sending()
    {
        var (userId, email, phoneId) = await SeedAsync(dialCode: null, number: "555 0100");

        await using var ctx = As(userId, email);
        var result = await ctx.Sender.Send(new SendPhoneVerificationCodeCommand(phoneId));

        Assert.Equal("Phone.InvalidNumber", result.Error.Code);
        Assert.Null(ctx.Get<CapturingSmsSender>().LastToPhoneNumber);
    }

    // ── changing a number ──────────────────────────────────────────────────

    /// <summary>A different number is unconfirmed again and a code texted to the old one no longer works; renaming alone changes nothing.</summary>
    [Fact]
    public async Task Changing_the_number_clears_the_confirmation_and_burns_open_codes()
    {
        var (userId, email, phoneId) = await SeedAsync(verified: true);
        await using (var seed = SeedDb())
        {
            seed.PhoneVerificationCodes.Add(new PhoneVerificationCode
            {
                Id = Guid.NewGuid(), PhoneNumberId = phoneId, UserId = userId, CodeHash = $"open-{Uid()}",
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5), CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-2),
            });
            await seed.SaveChangesAsync();
        }

        await using (var rename = As(userId, email))
        {
            Assert.True((await rename.Sender.Send(new UpdatePhoneNumberCommand(phoneId, "Work", null, null))).IsSuccess);
            await using var db = SeedDb();
            Assert.True((await db.PhoneNumbers.SingleAsync(p => p.Id == phoneId)).IsVerified);
            Assert.False((await db.PhoneVerificationCodes.SingleAsync(c => c.PhoneNumberId == phoneId)).IsConsumed);
        }

        await using var change = As(userId, email);
        Assert.True((await change.Sender.Send(new UpdatePhoneNumberCommand(phoneId, null, null, "+15559990000"))).IsSuccess);

        await using var verify = SeedDb();
        var phone = await verify.PhoneNumbers.SingleAsync(p => p.Id == phoneId);
        Assert.False(phone.IsVerified);
        Assert.Null(phone.VerifiedAt);
        Assert.True((await verify.PhoneVerificationCodes.SingleAsync(c => c.PhoneNumberId == phoneId)).IsConsumed);
    }

    /// <summary>The profile form's phone field follows the same rule as the phone-numbers endpoint, and re-submitting the same number keeps it confirmed.</summary>
    [Fact]
    public async Task Changing_the_profile_phone_clears_the_confirmation_but_resubmitting_it_does_not()
    {
        var (userId, email, phoneId) = await SeedAsync(dialCode: null, number: "+15551230001", verified: true);

        await using (var same = As(userId, email))
            Assert.True((await same.Sender.Send(Profile("+15551230001"))).IsSuccess);
        await using (var db = SeedDb())
            Assert.True((await db.PhoneNumbers.SingleAsync(p => p.Id == phoneId)).IsVerified);

        await using var changed = As(userId, email);
        Assert.True((await changed.Sender.Send(Profile("+15551230002"))).IsSuccess);
        await using var db2 = SeedDb();
        Assert.False((await db2.PhoneNumbers.SingleAsync(p => p.Id == phoneId)).IsVerified);
    }

    // ── MFA: confirmed numbers only, and the lock ──────────────────────────

    /// <summary>SMS and WhatsApp MFA cannot be switched on with an unconfirmed number; nothing is sent.</summary>
    [Theory]
    [InlineData(MfaChannel.Sms)]
    [InlineData(MfaChannel.WhatsApp)]
    public async Task Phone_mfa_requires_a_confirmed_number(MfaChannel channel)
    {
        var (userId, email, _) = await SeedAsync(verified: false);

        await using var ctx = As(userId, email);
        var result = await ctx.Sender.Send(new EnableMfaCommand(channel));

        Assert.False(result.IsSuccess);
        Assert.Equal("Mfa.PhoneNotConfirmed", result.Error.Code);
        Assert.Null(ctx.Get<CapturingSmsSender>().LastToPhoneNumber);
    }

    /// <summary>With a confirmed number SMS MFA starts, and the status says a confirmed number exists.</summary>
    [Fact]
    public async Task Sms_mfa_starts_with_a_confirmed_number_and_status_reports_it()
    {
        var (userId, email, phoneId) = await SeedAsync(verified: true);

        await using var status = As(userId, email);
        Assert.True((await status.Sender.Send(new GetMyMfaStatusQuery())).Value!.HasConfirmedPhoneNumber);
        await using var ctx = As(userId, email);
        var result = await ctx.Sender.Send(new EnableMfaCommand(MfaChannel.Sms));

        Assert.True(result.IsSuccess, result.Error.Message);
        await using var db = SeedDb();
        Assert.Equal((await db.PhoneNumbers.SingleAsync(p => p.Id == phoneId)).Number, ctx.Get<CapturingSmsSender>().LastToPhoneNumber);
    }

    /// <summary>A user with an unconfirmed number sees <c>hasPhoneNumber</c> true but <c>hasConfirmedPhoneNumber</c> false.</summary>
    [Fact]
    public async Task Status_distinguishes_an_unconfirmed_number()
    {
        var (userId, email, _) = await SeedAsync(verified: false);

        await using var ctx = As(userId, email);
        var status = (await ctx.Sender.Send(new GetMyMfaStatusQuery())).Value!;

        Assert.True(status.HasPhoneNumber);
        Assert.False(status.HasConfirmedPhoneNumber);
    }

    /// <summary>Decision #12: while SMS or WhatsApp MFA is on, the number cannot be changed (any route) or removed; the name can; turning the channel off frees it.</summary>
    [Theory]
    [InlineData(MfaChannel.Sms)]
    [InlineData(MfaChannel.WhatsApp)]
    public async Task The_mfa_number_is_locked_while_the_channel_is_on(MfaChannel channel)
    {
        var (userId, email, phoneId) = await SeedAsync(verified: true, smsMfa: channel == MfaChannel.Sms, whatsAppMfa: channel == MfaChannel.WhatsApp);

        await using (var change = As(userId, email))
            Assert.Equal("PhoneNumber.LockedByMfa", (await change.Sender.Send(new UpdatePhoneNumberCommand(phoneId, null, null, "+15559990000"))).Error.Code);
        await using (var profile = As(userId, email))
            Assert.Equal("PhoneNumber.LockedByMfa", (await profile.Sender.Send(Profile("+15559990000"))).Error.Code);
        await using (var delete = As(userId, email))
            Assert.Equal("PhoneNumber.LockedByMfa", (await delete.Sender.Send(new DeletePhoneNumberCommand(phoneId))).Error.Code);
        await using (var rename = As(userId, email))
            Assert.True((await rename.Sender.Send(new UpdatePhoneNumberCommand(phoneId, "Renamed", null, null))).IsSuccess);
        await using (var db = SeedDb())
        {
            var phone = await db.PhoneNumbers.SingleAsync(p => p.Id == phoneId);
            Assert.NotEqual("+15559990000", phone.Number);
            Assert.True(phone.IsVerified);
            await db.MfaSettings.Where(m => m.UserId == userId)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsSmsMfaEnabled, false).SetProperty(m => m.IsWhatsAppMfaEnabled, false));
        }

        await using var free = As(userId, email);
        Assert.True((await free.Sender.Send(new UpdatePhoneNumberCommand(phoneId, null, null, "+15559990000"))).IsSuccess);
        await using var gone = As(userId, email);
        Assert.True((await gone.Sender.Send(new DeletePhoneNumberCommand(phoneId))).IsSuccess);
    }

    /// <summary>Only the number MFA delivers to is locked: a second number of the same user can still be changed or deleted.</summary>
    [Fact]
    public async Task Other_numbers_of_the_user_are_not_locked()
    {
        var (userId, email, phoneId) = await SeedAsync(verified: true, smsMfa: true);
        Guid otherId = Guid.NewGuid();
        await using (var db = SeedDb())
        {
            db.PhoneNumbers.Add(new PhoneNumber
            {
                Id = otherId, UserId = userId, Number = "+15557770000", CreatedAt = DateTimeOffset.UtcNow.AddDays(1),
            });
            await db.SaveChangesAsync();
        }

        await using var ctx = As(userId, email);
        Assert.True((await ctx.Sender.Send(new UpdatePhoneNumberCommand(otherId, null, null, "+15556660000"))).IsSuccess);
        await using var del = As(userId, email);
        Assert.True((await del.Sender.Send(new DeletePhoneNumberCommand(otherId))).IsSuccess);
        await using var locked = As(userId, email);
        Assert.Equal("PhoneNumber.LockedByMfa", (await locked.Sender.Send(new DeletePhoneNumberCommand(phoneId))).Error.Code);
    }

    // ── helpers ────────────────────────────────────────────────────────────

    private static UpdateMyProfileCommand Profile(string phone) =>
        new(FirstName: null, LastName: null, Birthday: null, PhoneNumber: phone, Address: null, Postcode: null, City: null, Country: null);

    private static string UniqueNumber() => "+1555" + Random.Shared.Next(1_000_000, 9_999_999);

    private static string ExtractCode(string message) => SixDigits.Match(message).Value;

    /// <summary>Sends a code through a fresh context and returns the six digits the capturing sender recorded.</summary>
    private async Task<string> SendAndGetCodeAsync(Guid userId, string email, Guid phoneId)
    {
        await using var ctx = As(userId, email);
        var send = await ctx.Sender.Send(new SendPhoneVerificationCodeCommand(phoneId));
        Assert.True(send.IsSuccess, send.Error.Message);
        return ExtractCode(ctx.Get<CapturingSmsSender>().LastMessage!);
    }

    /// <summary>Moves every code of the number two minutes into the past so the cooldown has elapsed.</summary>
    private async Task BackdateCodesAsync(Guid phoneId)
    {
        await using var db = SeedDb();
        await db.PhoneVerificationCodes.Where(c => c.PhoneNumberId == phoneId)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.CreatedAt, DateTimeOffset.UtcNow.AddMinutes(-2)));
    }

    private async Task<(Guid UserId, string Email, Guid PhoneId)> SeedAsync(
        string? dialCode = null, string? number = null, bool verified = false, bool smsMfa = false, bool whatsAppMfa = false)
    {
        // A confirmed number is unique across accounts and the tests share one database, so every seeded number is its own
        // unless a test names one.
        number ??= UniqueNumber();
        var userId = Guid.NewGuid();
        var phoneId = Guid.NewGuid();
        var email = $"phone-{Uid()}@test.local";
        await using var db = SeedDb();
        db.Users.Add(new User
        {
            Id = userId, Email = email, FirstName = "Phone", PasswordHash = "x", IsActive = true, EmailVerified = true,
            Mfa = new MfaSettings { UserId = userId, IsSmsMfaEnabled = smsMfa, IsWhatsAppMfaEnabled = whatsAppMfa },
            Notifications = new NotificationSettings { UserId = userId },
            PhoneNumbers =
            [
                new PhoneNumber
                {
                    Id = phoneId, UserId = userId, DialCode = dialCode, Number = number, IsVerified = verified,
                    VerifiedAt = verified ? DateTimeOffset.UtcNow : null, CreatedAt = DateTimeOffset.UtcNow.AddDays(-1),
                    NormalizedNumber = verified && Core.Application.Common.Notifications.WhatsAppAddress.TryNormalize(dialCode, number, out var e164) ? e164 : null,
                },
            ],
        });
        await db.SaveChangesAsync();
        return (userId, email, phoneId);
    }
}
