using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Models;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly CoreDbContext _dbContext;
    private readonly ILogger<UserRepository> _logger;

    private readonly IAuthCache _cache;

    public UserRepository(CoreDbContext dbContext, ILogger<UserRepository> logger, IAuthCache cache)
    {
        _dbContext = dbContext;
        _logger = logger;
        _cache = cache;
    }

    public async Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _dbContext.Users.AnyAsync(u => u.Email == email && !u.IsDeleted, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed. Email={Email}", nameof(UserRepository), nameof(ExistsByEmailAsync), email);
            throw;
        }
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _dbContext.Users
                .Include(u => u.Mfa)
                .Include(u => u.Notifications)
                .FirstOrDefaultAsync(u => u.Email == email && !u.IsDeleted, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed. Email={Email}", nameof(UserRepository), nameof(GetByEmailAsync), email);
            throw;
        }
    }

    public async Task<User?> GetByEmailWithRoleAsync(string email, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _dbContext.Users
                .Include(u => u.Mfa)
                .Include(u => u.Notifications)
                .FirstOrDefaultAsync(u => u.Email == email && !u.IsDeleted, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed. Email={Email}", nameof(UserRepository), nameof(GetByEmailWithRoleAsync), email);
            throw;
        }
    }

    public async Task<User?> GetByUsernameWithRoleAsync(string normalizedUsername, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _dbContext.Users
                .Include(u => u.Mfa)
                .Include(u => u.Notifications)
                .FirstOrDefaultAsync(u => u.UsernameNormalized == normalizedUsername && !u.IsDeleted, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed", nameof(UserRepository), nameof(GetByUsernameWithRoleAsync));
            throw;
        }
    }

    public async Task<User?> GetByConfirmedPhoneWithRoleAsync(string e164, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _dbContext.Users
                .Include(u => u.Mfa)
                .Include(u => u.Notifications)
                .FirstOrDefaultAsync(
                    u => !u.IsDeleted && u.PhoneNumbers.Any(p => p.IsVerified && p.NormalizedNumber == e164),
                    cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed", nameof(UserRepository), nameof(GetByConfirmedPhoneWithRoleAsync));
            throw;
        }
    }

    public Task<int> ClearPhoneConfirmationsAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _dbContext.PhoneNumbers
            .Where(p => p.UserId == userId && (p.IsVerified || p.NormalizedNumber != null))
            .ExecuteUpdateAsync(s => s
                .SetProperty(p => p.IsVerified, false)
                .SetProperty(p => p.VerifiedAt, (DateTimeOffset?)null)
                .SetProperty(p => p.NormalizedNumber, (string?)null), cancellationToken);

    public async Task<bool> IsUsernameTakenAsync(string username, Guid? excludeUserId = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var normalized = UsernameRules.Normalize(username);
            return await _dbContext.Users.AsNoTracking().AnyAsync(
                u => u.UsernameNormalized == normalized && !u.IsDeleted && u.Id != excludeUserId, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed", nameof(UserRepository), nameof(IsUsernameTakenAsync));
            throw;
        }
    }

    public async Task<IReadOnlyList<string>> GetFreeUsernameSuggestionsAsync(string requestedUsername, CancellationToken cancellationToken = default)
    {
        try
        {
            var candidates = UsernameRules.SuggestionCandidates(requestedUsername);
            var normalized = candidates.Select(UsernameRules.Normalize).ToList();
            var taken = await _dbContext.Users.AsNoTracking()
                .Where(u => !u.IsDeleted && u.UsernameNormalized != null && normalized.Contains(u.UsernameNormalized))
                .Select(u => u.UsernameNormalized!)
                .ToListAsync(cancellationToken);
            return candidates.Where(c => !taken.Contains(UsernameRules.Normalize(c))).Take(UsernameRules.MaxSuggestions).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed", nameof(UserRepository), nameof(GetFreeUsernameSuggestionsAsync));
            throw;
        }
    }

    public async Task<Result> SaveChangesAsUsernameResultAsync(string? requestedUsername, CancellationToken cancellationToken = default)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
        catch (DbUpdateException ex) when (requestedUsername is not null
            && ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_Users_UsernameNormalized" })
        {
            _logger.LogWarning("Username unique index hit — a concurrent write took the name");
            var suggestions = await GetFreeUsernameSuggestionsAsync(requestedUsername, cancellationToken);
            return Result.Failure(Error.Conflict(UsernameRules.TakenCode, UsernameRules.TakenMessage(suggestions)));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed", nameof(UserRepository), nameof(SaveChangesAsUsernameResultAsync));
            throw;
        }
    }

    public async Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _dbContext.Users
                .Include(u => u.Mfa)
                .Include(u => u.Notifications)
                .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(UserRepository), nameof(GetByIdAsync), userId);
            throw;
        }
    }

    /// <summary>
    /// Retrieves a user by id including their role.
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The user including the role if found; otherwise null.</returns>
    public async Task<User?> GetIdentityAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _dbContext.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(UserRepository), nameof(GetIdentityAsync), userId);
            throw;
        }
    }

    public async Task<User?> GetByIdWithRoleAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _dbContext.Users
                .Include(u => u.Mfa)
                .Include(u => u.Notifications)
                .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(UserRepository), nameof(GetByIdWithRoleAsync), userId);
            throw;
        }
    }

    public async Task<User?> GetByIdWithRoleAndProfileCollectionsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _dbContext.Users
                .Include(u => u.Mfa)
                .Include(u => u.Notifications)
                .Include(u => u.Addresses)
                .Include(u => u.SocialLinks)
                .Include(u => u.PhoneNumbers)
                .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(UserRepository), nameof(GetByIdWithRoleAndProfileCollectionsAsync), userId);
            throw;
        }
    }

    public async Task<List<User>> GetByIdsAsync(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _dbContext.Users
                .Include(u => u.Mfa)
                .Include(u => u.Notifications)
                .Where(u => userIds.Contains(u.Id))
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed. UserIdCount={UserIdCount}", nameof(UserRepository), nameof(GetByIdsAsync), userIds.Count);
            throw;
        }
    }

    public async Task<List<string>> GetPermissionNamesByRoleIdAsync(Guid roleId, CancellationToken cancellationToken = default)
    {
        try
        {
            // Hot path (every authenticated request). Invalidated by RoleRepository on any change to the role's permissions.
            var key = AuthCacheKeys.RolePermissions(roleId);
            var cached = await _cache.GetAsync<List<string>>(key, cancellationToken);
            if (cached is not null) return cached;

            var names = await _dbContext.RolePermissions
                .Where(rp => rp.RoleId == roleId)
                .Join(_dbContext.Permissions, rp => rp.PermissionId, p => p.Id, (_, p) => p.Name)
                .Distinct()
                .ToListAsync(cancellationToken);
            await _cache.SetAsync(key, names, cancellationToken);
            return names;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed. RoleId={RoleId}", nameof(UserRepository), nameof(GetPermissionNamesByRoleIdAsync), roleId);
            throw;
        }
    }

    public async Task<List<Guid>> GetAllActiveUserIdsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _dbContext.Users
                .Where(u => u.IsActive && !u.IsDeleted)
                .Select(u => u.Id)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed", nameof(UserRepository), nameof(GetAllActiveUserIdsAsync));
            throw;
        }
    }

    public async Task<List<Guid>> GetActiveUserIdsByIdsAsync(
        IReadOnlyList<Guid> userIds,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _dbContext.Users
                .Where(u => u.IsActive && !u.IsDeleted && userIds.Contains(u.Id))
                .Select(u => u.Id)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed. UserIdCount={UserIdCount}", nameof(UserRepository), nameof(GetActiveUserIdsByIdsAsync), userIds.Count);
            throw;
        }
    }

    public async Task<List<UserPhoneContact>> GetFirstPhoneNumbersAsync(
        IReadOnlyList<Guid> userIds,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var rows = await _dbContext.PhoneNumbers
                .AsNoTracking()
                .Where(p => userIds.Contains(p.UserId))
                .OrderBy(p => p.CreatedAt)
                .Select(p => new UserPhoneContact(p.UserId, p.DialCode, p.Number))
                .ToListAsync(cancellationToken);
            return rows.GroupBy(r => r.UserId).Select(g => g.First()).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed. UserIdCount={UserIdCount}", nameof(UserRepository), nameof(GetFirstPhoneNumbersAsync), userIds.Count);
            throw;
        }
    }

    public async Task<int> CountOtherActivePlatformAdminsAsync(Guid excludedUserId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _dbContext.Users
                .CountAsync(u => u.IsPlatformAdmin && u.IsActive && !u.IsDeleted && u.Id != excludedUserId, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed. ExcludedUserId={ExcludedUserId}", nameof(UserRepository), nameof(CountOtherActivePlatformAdminsAsync), excludedUserId);
            throw;
        }
    }

    public async Task<MfaChannelImpact> GetMfaChannelImpactAsync(MfaChannel channel, IReadOnlyCollection<MfaChannel> otherUsableChannels, CancellationToken cancellationToken = default)
    {
        try
        {
            var active = _dbContext.Users.AsNoTracking().Where(u => u.IsActive && !u.IsDeleted);
            var onChannel = channel switch
            {
                MfaChannel.Totp => active.Where(u => u.Mfa.IsTotpMfaEnabled),
                MfaChannel.Email => active.Where(u => u.Mfa.IsEmailMfaEnabled),
                MfaChannel.Sms => active.Where(u => u.Mfa.IsSmsMfaEnabled),
                MfaChannel.WhatsApp => active.Where(u => u.Mfa.IsWhatsAppMfaEnabled),
                _ => active.Where(u => u.Mfa.IsPushMfaEnabled),
            };

            var totp = otherUsableChannels.Contains(MfaChannel.Totp);
            var email = otherUsableChannels.Contains(MfaChannel.Email);
            var sms = otherUsableChannels.Contains(MfaChannel.Sms);
            var whatsApp = otherUsableChannels.Contains(MfaChannel.WhatsApp);
            var push = otherUsableChannels.Contains(MfaChannel.PushNotification);

            var affected = await onChannel.CountAsync(cancellationToken);
            var stranded = await onChannel
                .Where(u => !(totp && u.Mfa.IsTotpMfaEnabled)
                            && !(email && u.Mfa.IsEmailMfaEnabled)
                            && !(sms && u.Mfa.IsSmsMfaEnabled)
                            && !(whatsApp && u.Mfa.IsWhatsAppMfaEnabled)
                            && !(push && u.Mfa.IsPushMfaEnabled)
                            && !_dbContext.RecoveryCodes.Any(r => r.UserId == u.Id && r.UsedAt == null))
                .CountAsync(cancellationToken);
            return new MfaChannelImpact(affected, stranded);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed. Channel={Channel}", nameof(UserRepository), nameof(GetMfaChannelImpactAsync), channel);
            throw;
        }
    }

    public void Add(User user)
    {
        try
        {
            _dbContext.Users.Add(user);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(UserRepository), nameof(Add), user.Id);
            throw;
        }
    }

    public void Remove(User user)
    {
        try
        {
            _dbContext.Users.Remove(user);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(UserRepository), nameof(Remove), user.Id);
            throw;
        }
    }

    public async Task<bool> RegisterFailedLoginAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        await _dbContext.Users
            .Where(u => u.Id == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.FailedLoginCount, u => u.FailedLoginCount + 1), cancellationToken);

        // Once the counter reaches the cap, lock and reset it. The condition lives in the UPDATE itself.
        var lockedUntil = DateTimeOffset.UtcNow.Add(User.LockDuration);
        var locked = await _dbContext.Users
            .Where(u => u.Id == userId && u.FailedLoginCount >= User.MaxFailedLogins)
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.LockedUntil, (DateTimeOffset?)lockedUntil)
                .SetProperty(u => u.FailedLoginCount, 0), cancellationToken);
        return locked > 0;
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed", nameof(UserRepository), nameof(SaveChangesAsync));
            throw;
        }
    }
}
