using Core.Domain.Identity;
using Xunit;

namespace Core.Test;

public sealed class UsernameRulesTests
{
    [Theory]
    [InlineData("abc")]
    [InlineData("Maria.K")]
    [InlineData("a_b-c.9")]
    [InlineData("  padded  ")]
    public void Valid_names_pass(string name) => Assert.Null(UsernameRules.Validate(name, false));

    [Theory]
    [InlineData("a@b.com")]
    [InlineData("has space")]
    [InlineData("ab")]
    [InlineData("")]
    [InlineData("josé")]
    [InlineData("名前名前")]
    [InlineData("semi;colon")]
    public void Invalid_names_are_refused_with_Username_Invalid(string name) =>
        Assert.Equal("Username.Invalid", UsernameRules.Validate(name, true));

    [Fact]
    public void Length_boundaries_are_3_to_50()
    {
        Assert.Equal("Username.Invalid", UsernameRules.Validate(new string('a', 2), false));
        Assert.Null(UsernameRules.Validate(new string('a', 3), false));
        Assert.Null(UsernameRules.Validate(new string('a', 50), false));
        Assert.Equal("Username.Invalid", UsernameRules.Validate(new string('a', 51), false));
    }

    [Theory]
    [InlineData("admin")]
    [InlineData("ADMIN")]
    [InlineData("Root")]
    [InlineData("noreply")]
    [InlineData("undefined")]
    public void Reserved_names_need_a_platform_admin(string name)
    {
        Assert.Equal("Username.Reserved", UsernameRules.Validate(name, false));
        Assert.Null(UsernameRules.Validate(name, true));
    }

    [Fact]
    public void Reserved_list_contains_the_agreed_minimum()
    {
        foreach (var n in new[] { "admin", "administrator", "root", "system", "support", "superadmin", "owner", "platform",
                     "staff", "moderator", "security", "noreply", "postmaster", "webmaster", "api", "null", "undefined" })
            Assert.Contains(n, UsernameRules.Reserved);
    }

    [Fact]
    public void Normalize_trims_and_lowercases() => Assert.Equal("maria.k", UsernameRules.Normalize("  Maria.K "));

    [Fact]
    public void Suggestion_candidates_are_deterministic_valid_and_never_reserved()
    {
        var a = UsernameRules.SuggestionCandidates("maria.k");
        Assert.Equal(a, UsernameRules.SuggestionCandidates("maria.k"));
        Assert.NotEmpty(a);
        Assert.All(a, c => Assert.Null(UsernameRules.Validate(c, false)));
        Assert.All(UsernameRules.SuggestionCandidates(new string('x', 50)), c => Assert.True(c.Length <= 50));
        Assert.All(UsernameRules.SuggestionCandidates("admin"), c => Assert.False(UsernameRules.IsReserved(c)));
    }
}
