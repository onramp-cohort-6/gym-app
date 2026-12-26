using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Features;
using Core.Domain.Identity;
using Microsoft.EntityFrameworkCore;

namespace Core.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    private static readonly Guid AdminRoleId = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly Guid DefaultWorkspaceId = Guid.Parse("00000000-0000-0000-0000-000000000010");

    /// <summary>The system user every migrated database carries (CoreDbContext.HasData) —
    /// infrastructure, not a real account, so it does not count as "existing installation".</summary>
    private static readonly Guid SeedSystemUserId = Guid.Parse("00000000-0000-0000-0000-000000000099");

    /// <summary>
    /// V1: only the platform admin creates gyms, so self-serve organisation creation starts switched off in every
    /// environment. Inserted only when there is no row: an admin who switches it on keeps it on.
    /// </summary>
    public static Task SeedFeatureDefaultsAsync(IFeatureSwitchRepository switches, CancellationToken cancellationToken = default)
        => switches.AddIfMissingAsync(
            FeatureRegistry.Keys.WorkspaceCreation, FeatureLevel.Platform, Guid.Empty, enabled: false, cancellationToken);

    /// <summary>
    /// Seeds the deployment's platform operator. Since batch A1 there is no SuperAdmin role —
    /// platform powers come from <see cref="User.IsPlatformAdmin"/>, and the user's workspace
    /// presence is an ordinary Admin membership in "Default Organization" like every other
    /// member.
    /// </summary>
    public static Task SeedSuperAdminAsync(CoreDbContext db, IPasswordHasher hasher)
        => SeedSuperAdminAsync(db, hasher, DevelopmentAdminEmail, DevelopmentAdminPassword);

    /// <summary>The well-known development credentials — never used outside Development
    /// (Program.cs requires <c>Seed:AdminEmail</c>/<c>Seed:AdminPassword</c> there).</summary>
    public const string DevelopmentAdminEmail = "admin@example.com";
    public const string DevelopmentAdminPassword = "Admin@1234";

    /// <summary>Seeds the platform operator with the given credentials, once — does nothing if
    /// any platform admin already exists. On a FIRST install only (no platform admin and no real
    /// users besides the migration-seeded system user).</summary>
    public static async Task SeedSuperAdminAsync(
        CoreDbContext db, IPasswordHasher hasher, string email, string password)
    {
        var exists = await db.Users.AnyAsync(u => u.IsPlatformAdmin);
        if (exists) return;

        var superAdminId = Guid.Parse("00000000-0000-0000-0000-000000000100");
        db.Users.Add(new User
        {
            Id = superAdminId,
            Email = email,
            PasswordHash = hasher.HashPassword(password),
            FirstName = "Super",
            LastName = "Admin",
            IsPlatformAdmin = true,
            // The development credentials are public knowledge — force a rotation
            // at first login instead of letting a deployment run on them.
            MustChangeCredentials = true,
            LastWorkspaceId = DefaultWorkspaceId,
            IsActive = true,
            IsDeleted = false,
            EmailVerified = true,
            CreatedAt = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero),
            CreatedBy = "System",
            Mfa = new MfaSettings { UserId = superAdminId },
            Notifications = new NotificationSettings { UserId = superAdminId }
        });

        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.Parse("00000000-0000-0000-0000-000000000101"),
            UserId = superAdminId,
            WorkspaceId = DefaultWorkspaceId,
            RoleId = AdminRoleId,
            IsActive = true,
            JoinedAt = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero),
            CreatedAt = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero),
            CreatedBy = "System"
        });

        await db.SaveChangesAsync();
    }
}
