using Core.Application.Features.Ai.Buddy;
using Core.Application.Features.Ai.Knowledge;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Core.Application;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Options;
using Core.Domain.Identity;
using Core.Infrastructure;
using Core.Infrastructure.Persistence;

namespace Core.Test.Infrastructure;

/// <summary>
/// Base class for all integration tests.
///
/// Provides:
///   - <see cref="As"/>       — builds a <see cref="TestContext"/> authenticated as a specific user.
///   - <see cref="AsAnon"/>   — builds a <see cref="TestContext"/> with no authenticated user
///                              (for public endpoints: register, login, refresh).
///   - <see cref="SeedDb"/>   — returns a raw <see cref="CoreDbContext"/> without the audit
///                              interceptor, used to insert test data directly into the database.
///   - <see cref="Uid"/>      — returns a compact unique string for test data (email addresses,
///                              names) to prevent cross-test data collisions.
///
/// Tests share the same PostgreSQL container (started once per collection by
/// <see cref="PgContainerFixture"/>) and generate unique IDs / emails via <see cref="Uid"/>
/// so they do not interfere with each other.
/// </summary>
public abstract class IntegrationTestBase(PgContainerFixture pg)
{
    // ── Seeded role IDs (must match CoreDbContext.SeedData stable GUIDs) ──────

    /// <summary>
    /// Legacy marker — the seeded Level-0 "SuperAdmin" role no longer exists (batch A1).
    /// Kept so tests can keep saying "this is a platform operator": user-factory helpers
    /// translate it to <see cref="AdminRoleId"/> + <c>IsPlatformAdmin = true</c>, and inline
    /// seeds set both properties.
    /// </summary>
    protected static readonly Guid SuperAdminRoleId = Guid.Parse("00000000-0000-0000-0000-000000000000");

    /// <summary>Level 1 — workspace administrator; holds the whole permission catalog.</summary>
    protected static readonly Guid AdminRoleId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    /// <summary>Level 2 — standard user, read-only business permissions.</summary>
    protected static readonly Guid UserRoleId = Guid.Parse("00000000-0000-0000-0000-000000000002");

    // ── Context factories ──────────────────────────────────────────────────────

    /// <summary>
    /// Builds a <see cref="TestContext"/> where every handler will see
    /// <paramref name="userId"/> / <paramref name="email"/> as the current caller.
    /// The user must already exist in the database so <c>CallerContextService</c>
    /// can load their role and permissions.
    ///
    /// <paramref name="workspaceId"/> is the session's workspace — the "workspace_id" claim.
    /// When omitted it is resolved like the login rule: the user's <c>LastWorkspaceId</c>
    /// if that membership is usable, otherwise their oldest active membership. A seeded user
    /// with no memberships at all gets a personal workspace + membership auto-provisioned
    /// (mirroring registration's invariant that every user holds at least one), with the
    /// membership carrying the user's <c>RoleId</c> so caller role/permissions match the
    /// pre-workspace-model behavior these tests were written against.
    /// </summary>
    protected TestContext As(Guid userId, string email = "test@test.local", Guid? sessionId = null, Guid? workspaceId = null)
        => Build(userId, email, sessionId, workspaceId ?? ResolveSessionWorkspaceId(userId));

    /// <summary>
    /// Builds a <see cref="TestContext"/> with no authenticated user.
    /// Suitable for public commands: <c>RegisterCommand</c>, <c>LoginQuery</c>,
    /// <c>RefreshCommand</c>, <c>LogoutCommand</c>.
    /// </summary>
    protected TestContext AsAnon()
        => Build(null, null, null, null);

    /// <summary>
    /// Like <see cref="As"/>, but the four delivery services are Logging-like: they report
    /// <c>DeliversExternally = false</c>, so the services registry marks Email/Sms/WhatsApp/Push
    /// as NOT active (the shipped default config).
    /// </summary>
    protected TestContext AsWithInactiveServices(Guid userId, string email = "test@test.local")
        => Build(userId, email, null, ResolveSessionWorkspaceId(userId), servicesActive: false);

    /// <summary>Anonymous variant of <see cref="AsWithInactiveServices"/>.</summary>
    protected TestContext AsAnonWithInactiveServices()
        => Build(null, null, null, null, servicesActive: false);

    /// <summary>
    /// Returns a raw <see cref="CoreDbContext"/> without the <c>AuditableEntityInterceptor</c>.
    /// Use this to seed test data directly — set <c>Id</c>, <c>Email</c>, etc. manually.
    /// The connection points at the shared test container.
    /// </summary>
    protected CoreDbContext SeedDb()
        => new(new DbContextOptionsBuilder<CoreDbContext>()
            .UseNpgsql(pg.ConnectionString)
            .Options);

    /// <summary>
    /// Returns a compact unique string (first 8 characters of a new GUID) suitable for
    /// use in email local-parts and entity names, keeping log output readable.
    /// </summary>
    protected static string Uid() => Guid.NewGuid().ToString("N")[..8];

    /// <summary>
    /// Flips <c>AppSettings.RequireEmailVerification</c> directly in the shared database.
    /// The app-wide <c>EmailVerificationBehavior</c> gate is seeded OFF, so any test that
    /// exercises the gate itself must opt in with <c>true</c> here and restore it to
    /// <c>false</c> in a <c>finally</c> block — the row is shared by the whole collection.
    /// </summary>
    protected async Task SetRequireEmailVerificationAsync(bool value)
    {
        await using var db = SeedDb();
        var settings = await db.AppSettings.SingleAsync(x => x.Id == AppSettings.SingletonId);
        settings.RequireEmailVerification = value;
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Writes a platform-level feature switch row directly in the shared database. Any test that does this
    /// MUST call <see cref="ResetFeatureSwitchesAsync"/> in a <c>finally</c> — the table is shared by the whole
    /// collection and a leaked "off" row breaks unrelated tests.
    /// </summary>
    protected async Task SetPlatformFeatureAsync(string key, bool enabled)
    {
        await using var db = SeedDb();
        await db.Database.ExecuteSqlRawAsync("DELETE FROM \"FeatureSwitches\" WHERE \"Key\" = {0} AND \"Level\" = 0", key);
        db.FeatureSwitches.Add(new Core.Domain.Features.FeatureSwitch
        {
            Id = Guid.NewGuid(), Key = key, Level = Core.Domain.Features.FeatureLevel.Platform,
            ScopeId = Guid.Empty, Enabled = enabled, UpdatedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Writes the gym's <c>GymPolicies.AdminsCanManageRoles</c> switch directly (raw SQL, so the tenancy filter does not
    /// get in the way). Default is off; a gym admin can create and edit roles only while it is on. Rows are per gym, so
    /// tests that use their own new workspace need no cleanup.
    /// </summary>
    protected async Task SetAdminsCanManageRolesAsync(Guid workspaceId, bool enabled)
    {
        await using var db = SeedDb();
        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO \"GymPolicies\" (\"WorkspaceId\", \"AdminsCanManageRoles\", \"MembersSeeSameLevel\", \"MembersSeeHigherLevel\", \"MembersSeeLowerLevel\") " +
            "VALUES ({0}, {1}, false, false, false) ON CONFLICT (\"WorkspaceId\") DO UPDATE SET \"AdminsCanManageRoles\" = {1}",
            workspaceId, enabled);
    }

    /// <summary>
    /// Turns <c>AdminsCanManageRoles</c> on for the gym that <paramref name="userId"/> signs in to (their session
    /// workspace). Use before <see cref="As"/> for callers of the role commands who are not platform admins.
    /// </summary>
    protected Task EnableRoleManagementForAsync(Guid userId)
        => SetAdminsCanManageRolesAsync(ResolveSessionWorkspaceId(userId)!.Value, true);

    /// <summary>Removes every feature switch row (everything inherits, so everything is on).</summary>
    protected async Task ResetFeatureSwitchesAsync()
    {
        await using var db = SeedDb();
        await db.Database.ExecuteSqlRawAsync("DELETE FROM \"FeatureSwitches\"");
    }

    // ── Private helpers ────────────────────────────────────────────────────────

    /// <summary>
    /// The workspace a session for <paramref name="userId"/> would land in: LastWorkspaceId
    /// when usable, else the oldest active membership in an active workspace — null when the
    /// user has no usable workspace (removed member tests) or doesn't exist (unauthorized
    /// tests; CallerContextService rejects before the membership lookup).
    /// A user with zero memberships gets a Personal workspace + membership auto-provisioned,
    /// mirroring the invariant registration enforces; the membership takes the user's RoleId
    /// so the caller's role level/permissions are unchanged versus the old single-role model.
    /// Synchronous on purpose — keeping <see cref="As"/> sync avoids touching ~400 call sites.
    /// </summary>
    private Guid? ResolveSessionWorkspaceId(Guid userId)
    {
        using var db = SeedDb();
        var user = db.Users.FirstOrDefault(u => u.Id == userId);
        if (user is null)
            return null;

        var allActive = db.WorkspaceMemberships
            .Include(m => m.Workspace)
            .Where(m => m.UserId == userId && m.IsActive)
            .OrderBy(m => m.JoinedAt)
            .ToList();

        if (allActive.Count == 0)
        {
            // No memberships: Personal workspace + Admin membership, the same shape
            // registration produces (every user owns their Personal workspace).
            var workspaceId = user.LastWorkspaceId ?? CreatePersonalWorkspace(db).Id;
            db.WorkspaceMemberships.Add(new Core.Domain.Identity.WorkspaceMembership
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                WorkspaceId = workspaceId,
                RoleId = AdminRoleId,
                IsActive = true,
                JoinedAt = DateTimeOffset.UtcNow,
            });
            user.LastWorkspaceId = workspaceId;
            db.SaveChanges();
            return workspaceId;
        }

        var usable = allActive.Where(m => m.Workspace.IsUsable).ToList();

        // Member of only deactivated workspaces → resolve to one anyway so the caller
        // gets the honest Auth.WorkspaceAccessRevoked, like the real auth path would.
        if (usable.Count == 0)
            return allActive[0].WorkspaceId;

        return (usable.FirstOrDefault(m => m.WorkspaceId == user.LastWorkspaceId) ?? usable[0]).WorkspaceId;
    }

    private static Core.Domain.Identity.Workspace CreatePersonalWorkspace(CoreDbContext db)
    {
        var workspace = new Core.Domain.Identity.Workspace { Id = Guid.NewGuid(), Name = "Personal" };
        db.Workspaces.Add(workspace);
        return workspace;
    }

    /// <summary>When set, contexts built afterwards use this cache instead of the no-op one (tests of cached reads, with a Redis fixture).</summary>
    protected IAuthCache? AuthCacheOverride { get; set; }

    /// <summary>When set, every context built afterwards counts the SQL commands it runs.</summary>
    protected SqlCommandCounter? SqlCounter { get; set; }

    /// <summary>The counting hasher of the most recently built context.</summary>
    protected CountingPasswordHasher PasswordHasherSpy { get; private set; } = null!;

    /// <summary>
    /// A context whose token is a support-session token (S6): the real user acting as
    /// <paramref name="actingRoleId"/> in <paramref name="workspaceId"/>.
    /// </summary>
    protected TestContext AsSupportSession(Guid userId, string email, Guid workspaceId, Guid actingRoleId)
        => Build(userId, email, null, workspaceId, supportRoleId: actingRoleId);

    /// <summary>
    /// A context whose principal came from the API-key scheme (Phase 13): <c>sub</c> is the key's creator,
    /// plus the workspace and the <c>api_key_id</c> — what <c>ApiKeyAuthenticationHandler</c> emits.
    /// </summary>
    protected TestContext AsApiKey(Guid creatorUserId, Guid workspaceId, Guid apiKeyId)
        => Build(creatorUserId, null, null, workspaceId, apiKeyId: apiKeyId);

    private TestContext Build(Guid? userId, string? email, Guid? sessionId, Guid? workspaceId, bool servicesActive = true, Guid? supportRoleId = null, Guid? apiKeyId = null)
    {
        var config = BuildConfig();
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(config);

        // Application + Infrastructure registrations
        services.AddApplication();
        services.AddInfrastructure(config);
        if (AuthCacheOverride is { } cache)
            services.AddSingleton(cache);

        // Tests that count the SQL statements a request sends set this before building a context.
        if (SqlCounter is { } counter)
            services.ConfigureDbContext<CoreDbContext>(options => options.AddInterceptors(counter));

        // Counting decorator over the real hasher — see LoginTimingTests.
        var hasherSpy = new CountingPasswordHasher(new Core.Infrastructure.Identity.PasswordHasher());
        PasswordHasherSpy = hasherSpy;
        services.Replace(ServiceDescriptor.Singleton<IPasswordHasher>(hasherSpy));

        // Options that Program.cs normally registers — required by validators and processors
        services.Configure<PasswordPolicyOptions>(config.GetSection("PasswordPolicy"));
        services.Configure<ImageProcessingOptions>(config.GetSection("ImageProcessing"));
        services.Configure<FileStorageOptions>(config.GetSection("FileStorage"));
        services.Configure<JwtOptions>(config.GetSection(JwtOptions.SectionName));
        // S9: the one-time-code email needs a support address (the template footer); a fixed test value.
        services.AddSingleton<IOptions<EmailOptions>>(Options.Create(new EmailOptions { SupportEmail = "support@test.local" }));
        services.AddSingleton<IValidateOptions<JwtOptions>>(new JwtOptionsValidator(isDevelopment: false));

        // Replace the real ICurrentUserService with the test stub
        services.RemoveAll<ICurrentUserService>();
        services.AddScoped<ICurrentUserService>(
            _ => new TestCurrentUserService { UserId = userId, Email = email, SessionId = sessionId, WorkspaceId = workspaceId, IsSupportSession = supportRoleId is not null, ActingRoleId = supportRoleId, ApiKeyId = apiKeyId });

        // Replace the logging stubs with capturing spies so tests can recover one-time
        // tokens/codes (verification links, MFA codes, etc.) that are only ever sent out.
        services.RemoveAll<IEmailSender>();
        services.AddScoped<CapturingEmailSender>(_ => new CapturingEmailSender { Active = servicesActive });
        services.AddScoped<IEmailSender>(sp => sp.GetRequiredService<CapturingEmailSender>());

        services.RemoveAll<ISmsSender>();
        services.AddScoped<CapturingSmsSender>(_ => new CapturingSmsSender { Active = servicesActive });
        services.AddScoped<ISmsSender>(sp => sp.GetRequiredService<CapturingSmsSender>());

        services.RemoveAll<IWhatsAppSender>();
        services.AddScoped<CapturingWhatsAppSender>(_ => new CapturingWhatsAppSender { Active = servicesActive });
        services.AddScoped<IWhatsAppSender>(sp => sp.GetRequiredService<CapturingWhatsAppSender>());

        services.RemoveAll<IPushNotificationSender>();
        services.AddScoped<CapturingPushNotificationSender>(_ => new CapturingPushNotificationSender { Active = servicesActive });
        services.AddScoped<IPushNotificationSender>(sp => sp.GetRequiredService<CapturingPushNotificationSender>());

        // Phase 9: the Google token validator is a fake (no network); active unless the services are inactive.
        services.RemoveAll<IGoogleTokenValidator>();
        services.AddSingleton<IGoogleTokenValidator>(new FakeGoogleTokenValidator { Active = servicesActive });

        services.RemoveAll<ISessionRevocationSignal>();
        services.AddScoped<CapturingSessionRevocationSignal>();
        services.AddScoped<ISessionRevocationSignal>(sp => sp.GetRequiredService<CapturingSessionRevocationSignal>());

        // Jobs engine: Hangfire is wired in Core.Api, not here, so the scheduler and the schedule synchronizer
        // are test doubles that record the call instead of enqueueing anything.
        services.Replace(ServiceDescriptor.Scoped<IJobScheduleSynchronizer, TestJobScheduleSynchronizer>());
        services.Replace(ServiceDescriptor.Scoped<IJobScheduler, TestJobScheduler>());

        // Webhooks (Phase 14): deliveries are "enqueued" into a recording double; tests run the processor explicitly.
        services.AddScoped<TestWebhookDeliveryScheduler>();
        services.Replace(ServiceDescriptor.Scoped<IWebhookDeliveryScheduler>(sp => sp.GetRequiredService<TestWebhookDeliveryScheduler>()));

        // Notification outbox (Phase 10): the immediate dispatch request is recorded; tests run the processor explicitly.
        services.AddScoped<TestNotificationOutboxScheduler>();
        services.Replace(ServiceDescriptor.Scoped<INotificationOutboxScheduler>(sp => sp.GetRequiredService<TestNotificationOutboxScheduler>()));

        services.AddScoped<TestMediaProcessingScheduler>();
        services.Replace(ServiceDescriptor.Scoped<IMediaProcessingScheduler>(sp => sp.GetRequiredService<TestMediaProcessingScheduler>()));

        services.AddScoped<TestKnowledgeIndexScheduler>();
        services.Replace(ServiceDescriptor.Scoped<IKnowledgeIndexScheduler>(sp => sp.GetRequiredService<TestKnowledgeIndexScheduler>()));

        // Chat events (M8.1-B): the SignalR publisher lives in Core.Api; tests record what would have been sent.
        services.AddScoped<CapturingChatEventPublisher>();
        services.Replace(ServiceDescriptor.Scoped<IChatEventPublisher>(sp => sp.GetRequiredService<CapturingChatEventPublisher>()));

        // Gym notices are recorded by a fake so other features' tests can see who would be told; GymNotifierTests uses the real notifier.
        // No network for the AI features: buddy matching embeds profiles and asks a chat model for the reason.
        services.AddScoped<FakeEmbeddingClient>();
        services.Replace(ServiceDescriptor.Scoped<IEmbeddingClient>(sp => sp.GetRequiredService<FakeEmbeddingClient>()));
        services.AddScoped<FakeChatModelClient>();
        services.Replace(ServiceDescriptor.Scoped<Core.Application.Features.Ai.Chat.IChatModelClient>(sp => sp.GetRequiredService<FakeChatModelClient>()));
        services.AddScoped<FakeBuddyExplainer>();
        services.Replace(ServiceDescriptor.Scoped<IBuddyExplainer>(sp => sp.GetRequiredService<FakeBuddyExplainer>()));

        services.AddScoped<CapturingGymNotifier>();
        services.Replace(ServiceDescriptor.Scoped<IGymNotifier>(sp => sp.GetRequiredService<CapturingGymNotifier>()));

        return new TestContext(services.BuildServiceProvider());
    }

    private IConfiguration BuildConfig() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                // ── Database ──────────────────────────────────────────────
                ["ConnectionStrings:CoreDb"] = pg.ConnectionString,

                // ── JWT ───────────────────────────────────────────────────
                ["Jwt:Key"]              = "integration-test-jwt-signing-key-minimum-32-chars!",
                ["Jwt:Issuer"]           = "core-test",
                ["Jwt:Audience"]         = "core-test",
                ["Jwt:ExpiresInMinutes"] = "60",

                // ── Password policy (mirrors appsettings.json defaults) ───
                ["PasswordPolicy:MinLength"]        = "12",
                ["PasswordPolicy:RequireUppercase"] = "true",
                ["PasswordPolicy:RequireLowercase"] = "true",
                ["PasswordPolicy:RequireDigit"]     = "true",
                ["PasswordPolicy:RequireSpecialChar"] = "true",

                // ── Webhooks: the tests' fake receiver listens on loopback over plain HTTP ──
                ["Webhooks:AllowInsecureHttp"]   = "true",
                ["Webhooks:AllowPrivateNetworks"] = "true",
                ["Webhooks:TimeoutSeconds"]      = "3",

                // ── File storage ──────────────────────────────────────────
                ["FileStorage:Provider"]           = "Local",
                ["FileStorage:Local:BasePath"]     = Path.Combine(Path.GetTempPath(), "core-test-uploads"),
                ["FileStorage:Local:BaseUrl"]      = "/uploads/avatars",

                // ── Image processing ──────────────────────────────────────
                ["ImageProcessing:MaxFileSizeBytes"]     = "5242880",
                ["ImageProcessing:MaxSourcePixels"]      = "40000000",
                ["ImageProcessing:MaxWidthPx"]           = "400",
                ["ImageProcessing:MaxHeightPx"]          = "400",
                ["ImageProcessing:WebPQuality"]          = "85",
                ["ImageProcessing:AllowedMimeTypes:0"]   = "image/jpeg",
                ["ImageProcessing:AllowedMimeTypes:1"]   = "image/png",
                ["ImageProcessing:AllowedMimeTypes:2"]   = "image/webp",
                ["ImageProcessing:AllowedMimeTypes:3"]   = "image/gif",
            })
            .Build();
}
