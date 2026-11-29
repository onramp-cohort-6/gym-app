namespace Core.Application.Common.Options;

public sealed class PasswordPolicyOptions
{
    public int MinLength { get; init; } = 12;
    public bool RequireUppercase { get; init; } = true;
    public bool RequireLowercase { get; init; } = true;
    public bool RequireDigit { get; init; } = true;
    public bool RequireSpecialChar { get; init; } = true;
}
