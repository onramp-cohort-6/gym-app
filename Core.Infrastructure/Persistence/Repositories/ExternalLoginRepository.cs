using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using Core.Application.Common;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class ExternalLoginRepository(
    CoreDbContext dbContext,
    ILogger<ExternalLoginRepository> logger) : IExternalLoginRepository
{
    public async Task<ExternalLogin?> GetByProviderSubjectAsync(string provider, string subject, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.ExternalLogins
                .FirstOrDefaultAsync(l => l.Provider == provider && l.Subject == subject, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(ExternalLoginRepository), nameof(GetByProviderSubjectAsync));
            throw;
        }
    }

    public async Task<ExternalLogin?> GetByUserAndProviderAsync(Guid userId, string provider, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.ExternalLogins
                .FirstOrDefaultAsync(l => l.UserId == userId && l.Provider == provider, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(ExternalLoginRepository), nameof(GetByUserAndProviderAsync), userId);
            throw;
        }
    }

    public async Task<List<ExternalLogin>> ListByUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.ExternalLogins
                .Where(l => l.UserId == userId)
                .OrderBy(l => l.CreatedAt)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(ExternalLoginRepository), nameof(ListByUserAsync), userId);
            throw;
        }
    }

    public void Add(ExternalLogin login) => dbContext.ExternalLogins.Add(login);

    public void Remove(ExternalLogin login) => dbContext.ExternalLogins.Remove(login);

    public async Task<Result> SaveChangesAsLinkResultAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "IX_ExternalLogins_Provider_Subject" or "IX_ExternalLogins_UserId_Provider"
        })
        {
            logger.LogWarning("External login unique index hit — a concurrent request linked the same identity");
            return Result.Failure(Error.Conflict("ExternalLogin.AlreadyLinked", "This Google account is already connected."));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(ExternalLoginRepository), nameof(SaveChangesAsLinkResultAsync));
            throw;
        }
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(ExternalLoginRepository), nameof(SaveChangesAsync));
            throw;
        }
    }
}
