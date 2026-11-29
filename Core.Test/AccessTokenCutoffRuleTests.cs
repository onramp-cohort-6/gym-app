using Core.Application.Common;
using Xunit;

namespace Core.Test;

/// <summary>
/// Pure unit tests for the same-second cutoff rule behind access-token revocation.
/// JWT <c>iat</c> is whole-second precision; the stored cutoff has sub-second precision —
/// both are truncated to seconds before comparing, so a token minted inside the same
/// whole second as the cutoff survives while anything earlier is revoked.
/// </summary>
public sealed class AccessTokenCutoffRuleTests
{
    private static readonly DateTimeOffset Cutoff = new(2026, 1, 1, 12, 0, 0, 500, TimeSpan.Zero);

    [Fact]
    public void Null_cutoff_never_revokes()
    {
        Assert.False(AccessTokenCutoffRule.IsRevoked(Cutoff.AddDays(-1), null));
        Assert.False(AccessTokenCutoffRule.IsRevoked(Cutoff.AddDays(1), null));
    }

    [Fact]
    public void Token_issued_before_the_cutoff_second_is_revoked()
    {
        Assert.True(AccessTokenCutoffRule.IsRevoked(new DateTimeOffset(2026, 1, 1, 11, 59, 59, TimeSpan.Zero), Cutoff));
    }

    [Fact]
    public void Token_issued_in_the_same_second_as_the_cutoff_survives()
    {
        // Cutoff = 12:00:00.500 — a token stamped iat=12:00:00 (any sub-second instant in
        // that second) cannot be distinguished from one minted before the cutoff was
        // stored, so it must survive.
        Assert.False(AccessTokenCutoffRule.IsRevoked(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero), Cutoff));
    }

    [Fact]
    public void Token_issued_after_the_cutoff_survives()
    {
        Assert.False(AccessTokenCutoffRule.IsRevoked(new DateTimeOffset(2026, 1, 1, 12, 0, 1, TimeSpan.Zero), Cutoff));
    }

    [Fact]
    public void Whole_second_boundary_is_exact()
    {
        var wholeSecond = new DateTimeOffset(2026, 1, 1, 12, 0, 0, 0, TimeSpan.Zero);
        Assert.False(AccessTokenCutoffRule.IsRevoked(wholeSecond, wholeSecond));
        Assert.True(AccessTokenCutoffRule.IsRevoked(wholeSecond.AddSeconds(-1), wholeSecond));
        Assert.False(AccessTokenCutoffRule.IsRevoked(wholeSecond.AddSeconds(1), wholeSecond));
    }

    [Fact]
    public void Sub_second_iat_is_truncated_like_jwt_precision()
    {
        // Defensive: even if a caller hands in sub-second precision, it truncates the
        // same way the JWT iat claim does.
        var iat = new DateTimeOffset(2026, 1, 1, 12, 0, 0, 900, TimeSpan.Zero);
        var earlierCutoff = new DateTimeOffset(2026, 1, 1, 12, 0, 0, 100, TimeSpan.Zero);
        Assert.False(AccessTokenCutoffRule.IsRevoked(iat, earlierCutoff));
    }
}
