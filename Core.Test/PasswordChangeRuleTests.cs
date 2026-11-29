using Core.Domain.Identity;
using Xunit;

namespace Core.Test;

/// <summary>Truth table of <see cref="PasswordChangeRule"/> — Personal/Managed x flag x since x changed-at.</summary>
public sealed class PasswordChangeRuleTests
{
    private static readonly DateTimeOffset Since = new(2026, 11, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Before = Since.AddDays(-3);
    private static readonly DateTimeOffset After = Since.AddDays(3);

    [Theory]
    [InlineData(true, WorkspaceKind.Managed)]
    [InlineData(true, WorkspaceKind.Personal)]
    public void The_users_own_flag_always_forces(bool flag, WorkspaceKind kind) =>
        Assert.True(PasswordChangeRule.IsRequired(flag, After, kind, null));

    [Fact]
    public void Managed_with_since_forces_a_member_whose_password_is_older() =>
        Assert.True(PasswordChangeRule.IsRequired(false, Before, WorkspaceKind.Managed, Since));

    [Fact]
    public void Managed_with_since_does_not_force_a_member_who_changed_after() =>
        Assert.False(PasswordChangeRule.IsRequired(false, After, WorkspaceKind.Managed, Since));

    [Fact]
    public void An_unknown_change_date_is_never_older_than_the_requirement() =>
        Assert.False(PasswordChangeRule.IsRequired(false, null, WorkspaceKind.Managed, Since));

    [Fact]
    public void No_requirement_means_nobody_is_forced() =>
        Assert.False(PasswordChangeRule.IsRequired(false, Before, WorkspaceKind.Managed, null));

    [Fact]
    public void Personal_is_never_forced_by_the_organisation_date() =>
        Assert.False(PasswordChangeRule.IsRequired(false, Before, WorkspaceKind.Personal, Since));
}
