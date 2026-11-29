using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces;

/// <summary>
/// Write-side seam for the installation-level <c>AppSettings</c> fields that feature
/// code must never touch directly (same rule as reads going through
/// <see cref="Policy.IOrganisationPolicy"/>): today the first-run setup flag. Implemented in Infrastructure over the settings repository; feature
/// handlers call this instead of <c>IAppSettingsRepository</c> so the architecture
/// test keeps feature code free of AppSettings.
/// </summary>
public interface IInstallationSettingsWriter
{
    /// <summary>Persists whether the first-run setup wizard is completed.</summary>
    Task SetSetupCompletedAsync(bool completed, CancellationToken cancellationToken = default);
}
