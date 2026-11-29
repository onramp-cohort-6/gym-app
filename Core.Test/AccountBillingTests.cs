using Core.Application.Features.Account.Queries.GetMyBilling;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

[Collection("Integration")]
public sealed class AccountBillingTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    /// <summary>
    /// <see cref="GetMyBillingQueryHandler"/> returns a fully hardcoded <see cref="BillingResponse"/> —
    /// no database query backs it. This test pins the exact literal values, so any change to the
    /// hardcoded payload will be caught here rather than by a loose <c>NotNull</c>/<c>NotEmpty</c> check.
    /// </summary>
    [Fact]
    public async Task GetMyBilling_returns_exact_hardcoded_field_values()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new GetMyBillingQuery());

        Assert.True(result.IsSuccess);
        var billing = result.Value!;

        Assert.Equal("Starter", billing.CurrentPlan.Plan);
        Assert.Equal("active", billing.CurrentPlan.Status);
        Assert.Equal("monthly", billing.CurrentPlan.BillingCycle);
        Assert.Equal(1759276800L, billing.CurrentPlan.NextPaymentDate);
        Assert.Equal(29m, billing.CurrentPlan.Amount);

        var paymentMethod = Assert.Single(billing.PaymentMethods);
        Assert.Equal("1", paymentMethod.CardId);
        Assert.Equal("John Doe", paymentMethod.CardHolderName);
        Assert.Equal("VISA", paymentMethod.CardType);
        Assert.Equal("12", paymentMethod.ExpMonth);
        Assert.Equal("2026", paymentMethod.ExpYear);
        Assert.Equal("4242", paymentMethod.Last4Number);
        Assert.True(paymentMethod.Primary);

        var transaction = Assert.Single(billing.TransactionHistory);
        Assert.Equal("txn_1", transaction.Id);
        Assert.Equal("Starter Plan", transaction.Item);
        Assert.Equal("paid", transaction.Status);
        Assert.Equal(29m, transaction.Amount);
        Assert.Equal(1751404800L, transaction.Date);
    }

    /// <summary>
    /// A soft-deleted caller must be rejected by <c>CallerContextService.LoadAsync</c> even though
    /// the JWT carries a valid userId/email — the <c>user.IsDeleted</c> check short-circuits before
    /// the (hardcoded) billing payload is ever produced.
    /// </summary>
    [Fact]
    public async Task GetMyBilling_deleted_caller_returns_unauthorized()
    {
        var user = await SeedUserAsync(isDeleted: true);

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new GetMyBillingQuery());

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    /// <summary>
    /// An inactive caller must be rejected by <c>CallerContextService.LoadAsync</c> — the
    /// <c>!user.IsActive</c> check short-circuits before the billing payload is produced.
    /// </summary>
    [Fact]
    public async Task GetMyBilling_inactive_caller_returns_unauthorized()
    {
        var user = await SeedUserAsync(isActive: false);

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new GetMyBillingQuery());

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    /// <summary>
    /// A userId that was never seeded in the database (distinct from the anonymous/no-claims case
    /// covered elsewhere) must hit the <c>user is null</c> branch in <c>CallerContextService.LoadAsync</c>
    /// and return Auth.Unauthorized.
    /// </summary>
    [Fact]
    public async Task GetMyBilling_nonexistent_user_id_returns_unauthorized()
    {
        await using var ctx = As(Guid.NewGuid(), "ghost@test.local");
        var result = await ctx.Sender.Send(new GetMyBillingQuery());

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    /// <summary>
    /// Because the handler builds the response from static literals rather than querying the database,
    /// repeated calls for the same authenticated user must return identical <see cref="BillingResponse"/>
    /// values every time. Compared with <see cref="Assert.Equivalent(object, object, bool)"/> rather
    /// than <see cref="Assert.Equal{T}(T, T)"/>: the record's <c>IReadOnlyList</c> members compare by
    /// reference under <c>Equal</c>, so two separately-constructed-but-identical responses can never
    /// be <c>Equal</c> — only a structural comparison verifies the intent.
    /// </summary>
    [Fact]
    public async Task GetMyBilling_is_idempotent_across_repeated_calls()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var first = await ctx.Sender.Send(new GetMyBillingQuery());
        var second = await ctx.Sender.Send(new GetMyBillingQuery());

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        Assert.Equivalent(first.Value, second.Value, strict: true);
    }

    /// <summary>
    /// Anonymous callers (no userId/email claims at all) must be rejected by
    /// <c>CallerContextService.LoadAsync</c> before the billing payload is produced.
    /// </summary>
    [Fact]
    public async Task GetMyBilling_anonymous_returns_unauthorized()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new GetMyBillingQuery());
        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    /// <summary>
    /// Seeds a user directly via <see cref="IntegrationTestBase.SeedDb"/>, bypassing the
    /// <c>AuditableEntityInterceptor</c>, so tests can control <c>IsActive</c>/<c>IsDeleted</c> exactly.
    /// </summary>
    private async Task<User> SeedUserAsync(bool isActive = true, bool isDeleted = false)
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"billing-{Uid()}@test.local",
            PasswordHash = "x",
            IsActive = isActive,
            IsDeleted = isDeleted,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }
}
