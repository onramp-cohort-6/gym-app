using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Core.Domain.Common;
using Core.Infrastructure.Persistence;
using Xunit;

namespace Core.Test;

/// <summary>
/// Tenancy architecture rules (docs/gym/er-diagrams.md, "Tenancy rule" and the tenancy matrix).
/// The EF model is built without a database connection, so these tests need no Docker.
/// </summary>
public sealed class TenancyArchitectureTests
{
    /// <summary>How a table relates to the gym (workspace) that owns it.</summary>
    private enum Kind
    {
        /// <summary>Starter table that carries a WorkspaceId and is filtered explicitly by its handlers, not by the global filter.</summary>
        GymExplicit,
        /// <summary>Owned by one user, not by a gym.</summary>
        User,
        /// <summary>Platform owned, shared by every gym.</summary>
        Global,
        /// <summary>Anything else; the reason says why.</summary>
        Other,
    }

    // EVERY entity of the EF model that does not implement IGymScoped must be listed here, with the reason.
    // A new table that is neither IGymScoped nor listed fails the build.
    private static readonly Dictionary<string, (Kind Kind, string Reason)> Classified = new()
    {
        // Gym scoped by a WorkspaceId, filtered explicitly (starter tables, see CLAUDE.md "Gym platform").
        ["ApiKey"] = (Kind.GymExplicit, "WorkspaceId; key lookup happens before a session workspace exists"),
        ["AssistantGrant"] = (Kind.GymExplicit, "WorkspaceId; read across workspaces by platform admin screens"),
        ["Role"] = (Kind.GymExplicit, "WorkspaceId, null = global role"),
        ["Ticket"] = (Kind.GymExplicit, "WorkspaceId"),
        ["WebhookDelivery"] = (Kind.GymExplicit, "WorkspaceId; the dispatch job reads across workspaces"),
        ["WebhookSubscription"] = (Kind.GymExplicit, "WorkspaceId"),
        ["IdempotencyRecord"] = (Kind.GymExplicit, "UserId + WorkspaceId from the token claims; the middleware runs before the session gym is set"),
        ["WorkspaceInvite"] = (Kind.GymExplicit, "WorkspaceId; the public accept link has no session"),
        ["WorkspaceMembership"] = (Kind.GymExplicit, "WorkspaceId; read at sign-in before a session workspace exists"),

        // User scoped.
        ["User"] = (Kind.User, "the identity; belongs to many gyms"),
        ["Address"] = (Kind.User, "profile data of a user"),
        ["SocialLink"] = (Kind.User, "profile data of a user"),
        ["PhoneNumber"] = (Kind.User, "profile data of a user"),
        ["MfaSettings"] = (Kind.User, "one row per user"),
        ["NotificationSettings"] = (Kind.User, "one row per user"),
        ["PushDevice"] = (Kind.User, "device of a user"),
        ["RefreshToken"] = (Kind.User, "session of a user (CurrentWorkspaceId is a pointer, not ownership)"),
        ["RecoveryCode"] = (Kind.User, "MFA recovery code of a user"),
        ["EmailVerificationToken"] = (Kind.User, "code of a user"),
        ["PasswordResetCode"] = (Kind.User, "code of a user"),
        ["MfaResetRequest"] = (Kind.User, "request of a user"),
        ["PhoneVerificationCode"] = (Kind.User, "code of a user"),
        ["MfaOneTimeCode"] = (Kind.User, "code of a user"),
        ["ConsumedMfaChallenge"] = (Kind.User, "sign-in challenge marker, no gym yet"),
        ["ExternalLogin"] = (Kind.User, "linked sign-in of a user"),
        ["UserActivityGroup"] = (Kind.User, "personal activity timeline"),
        ["UserActivityEvent"] = (Kind.User, "child of UserActivityGroup"),
        ["UserNotification"] = (Kind.User, "per-recipient state; nullable WorkspaceId copied from the notification"),

        // Global (platform owned).
        ["Permission"] = (Kind.Global, "platform owned catalogue"),
        ["AppSettings"] = (Kind.Global, "singleton platform settings"),
        ["AppIntegration"] = (Kind.Global, "platform integrations"),
        ["ChangelogRelease"] = (Kind.Global, "app-wide"),
        ["ChangelogEntry"] = (Kind.Global, "app-wide"),
        ["JobDefinition"] = (Kind.Global, "platform job engine"),
        ["JobRun"] = (Kind.Global, "platform job engine"),
        ["JobRunLog"] = (Kind.Global, "platform job engine"),
        ["DataProtectionKey"] = (Kind.Global, "key ring of the framework"),
        ["Level"] = (Kind.Global, "platform owned levels, the same in every gym"),
        ["Badge"] = (Kind.Global, "platform owned badges, the same in every gym"),

        // Other.
        ["Workspace"] = (Kind.Other, "tenant root"),
        ["RolePermission"] = (Kind.Other, "scoped through Roles"),
        ["TicketComment"] = (Kind.Other, "child of Ticket, no WorkspaceId of its own (starter)"),
        ["WebhookDeliveryAttempt"] = (Kind.Other, "child of WebhookDelivery, no WorkspaceId of its own (starter)"),
        ["FeatureSwitch"] = (Kind.Other, "polymorphic scope (platform, gym or membership)"),
        ["ActivityLog"] = (Kind.Other, "nullable WorkspaceId, written by the platform too"),
        ["Notification"] = (Kind.Other, "nullable WorkspaceId, null = platform-wide"),
        ["NotificationRecipient"] = (Kind.Other, "nullable WorkspaceId, null = platform-wide"),
        ["NotificationOutboxMessage"] = (Kind.Other, "nullable WorkspaceId, null = platform-wide"),
        ["OutboxEvent"] = (Kind.Other, "nullable WorkspaceId, no FK, null = global event"),
    };

    private static List<IEntityType> ModelEntities()
    {
        var options = new DbContextOptionsBuilder<CoreDbContext>()
            .UseNpgsql("Host=localhost;Database=model-only")
            .Options;
        using var context = new CoreDbContext(options);
        return context.GetService<IDesignTimeModel>().Model.GetEntityTypes().ToList();
    }

    /// <summary>A gym scoped entity (IGymScoped) must have a required Guid WorkspaceId column.</summary>
    [Fact]
    public void Gym_scoped_entities_have_a_required_WorkspaceId()
    {
        var violations = ModelEntities()
            .Where(e => typeof(IGymScoped).IsAssignableFrom(e.ClrType))
            .Where(e => e.FindProperty(nameof(IGymScoped.WorkspaceId)) is not { IsNullable: false } p || p.ClrType != typeof(Guid))
            .Select(e => e.ClrType.Name)
            .ToList();

        Assert.True(violations.Count == 0, "Gym scoped entities without a required Guid WorkspaceId: " + string.Join(", ", violations));
    }

    /// <summary>Every table is gym scoped (IGymScoped) or listed in the classification with a reason; nothing is silently unscoped.</summary>
    [Fact]
    public void Every_entity_is_gym_scoped_or_classified()
    {
        var unclassified = ModelEntities()
            .Where(e => !typeof(IGymScoped).IsAssignableFrom(e.ClrType))
            .Select(e => e.ClrType.Name)
            .Where(name => !Classified.ContainsKey(name))
            .Distinct()
            .OrderBy(n => n)
            .ToList();

        Assert.True(unclassified.Count == 0,
            "Entities that are neither IGymScoped nor classified in TenancyArchitectureTests (add WorkspaceId + IGymScoped, or classify with a reason and add a row to the tenancy matrix): "
            + string.Join(", ", unclassified));
    }

    /// <summary>A table classified as gym scoped must really carry a WorkspaceId, and the classification must not list removed or already-scoped entities.</summary>
    [Fact]
    public void Classification_matches_the_model()
    {
        var entities = ModelEntities().GroupBy(e => e.ClrType.Name).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

        var missingWorkspaceId = Classified
            .Where(c => c.Value.Kind == Kind.GymExplicit)
            .Where(c => !entities.TryGetValue(c.Key, out var e) || e.FindProperty("WorkspaceId") is null)
            .Select(c => c.Key)
            .ToList();
        Assert.True(missingWorkspaceId.Count == 0, "Classified as gym scoped but no WorkspaceId: " + string.Join(", ", missingWorkspaceId));

        var stale = Classified.Keys.Where(k => !entities.ContainsKey(k)).ToList();
        Assert.True(stale.Count == 0, "Classified entities that no longer exist: " + string.Join(", ", stale));

        var shadowed = Classified.Keys.Where(k => entities.TryGetValue(k, out var e) && typeof(IGymScoped).IsAssignableFrom(e.ClrType)).ToList();
        Assert.True(shadowed.Count == 0, "Classified but already IGymScoped (remove from the list): " + string.Join(", ", shadowed));
    }
}
