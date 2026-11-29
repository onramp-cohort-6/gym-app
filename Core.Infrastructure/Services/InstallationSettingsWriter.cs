using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Infrastructure.Services;

/// <summary>
/// Scoped implementation of <see cref="IInstallationSettingsWriter"/> over
/// <see cref="IAppSettingsRepository"/> — the only write path feature code has to the
/// installation-mode and sign-up-pause fields. Each method loads the singleton row,
/// mutates one field and saves; callers own ordering relative to their other writes.
/// </summary>
public sealed class InstallationSettingsWriter(IAppSettingsRepository appSettingsRepository)
    : IInstallationSettingsWriter
{
    public async Task SetSetupCompletedAsync(bool completed, CancellationToken cancellationToken = default)
    {
        var settings = await appSettingsRepository.GetAsync(cancellationToken);
        settings.SetupCompleted = completed;
        await appSettingsRepository.SaveChangesAsync(cancellationToken);
    }
}
