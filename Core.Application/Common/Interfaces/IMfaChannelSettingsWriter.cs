using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces;

/// <summary>
/// The only write path feature code has to the per-channel MFA switches and the retire state
/// on <c>AppSettings</c> (same rule as reads going through <c>IOrganisationPolicy</c>).
/// </summary>
public interface IMfaChannelSettingsWriter
{
    /// <summary>Sets the platform switch of <paramref name="channel"/>; clears the retire state when it belongs to that channel.</summary>
    Task SetSwitchAsync(MfaChannel channel, bool enabled, CancellationToken cancellationToken = default);

    /// <summary>Starts retire-before-off: the channel stays usable until <paramref name="deadline"/>.</summary>
    Task StartRetireAsync(MfaChannel channel, DateTimeOffset deadline, CancellationToken cancellationToken = default);
}
