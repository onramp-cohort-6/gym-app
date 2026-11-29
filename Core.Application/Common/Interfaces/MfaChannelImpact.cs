namespace Core.Application.Common.Interfaces;

/// <summary>
/// Who relies on a channel: <see cref="Affected"/> active users have it enabled;
/// <see cref="Stranded"/> of them would be left with no other usable channel and no unused
/// recovery code if it went away.
/// </summary>
public sealed record MfaChannelImpact(int Affected, int Stranded);
