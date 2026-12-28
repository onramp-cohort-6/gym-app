using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Core.Api.Authentication;
using Core.Api.Authorization;
using Core.Api.Common.Serialization;
using Core.Api.Health;
using Core.Api.Hubs;
using Core.Api.Jobs;
using Core.Api.Middleware;
using Core.Api.OpenApi;
using Core.Api.RateLimiting;
using Core.Api.Services;
using Core.Api.Spa;
using Core.Api.Stubs;
using Core.Application;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Options;
using Core.Infrastructure;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, loggerConfiguration) =>
    loggerConfiguration.ReadFrom.Configuration(context.Configuration));

builder.Services.AddControllers(options =>
        options.ModelBinderProviders.Insert(0, new GymLocalValueModelBinderProvider()))
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new DateTimeOffsetFormatConverter());
        options.JsonSerializerOptions.Converters.Add(new DateOnlyFormatConverter());
        options.JsonSerializerOptions.Converters.Add(new TimeOnlyFormatConverter());
    });
builder.Services.AddSignalR();
builder.Services.AddSingleton<IUserIdProvider, ClaimsUserIdProvider>();
builder.Services.AddSingleton<HubConnectionRegistry>();
builder.Services.AddOpenApi(options =>
{
    // 3.1, not the newer default: the client generators (Dart S0.3, TypeScript S0.4) read 3.1.
    options.OpenApiVersion = Microsoft.OpenApi.OpenApiSpecVersion.OpenApi3_1;
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
    options.AddDocumentTransformer<GymContractTransformer>();
    options.AddDocumentTransformer<NoServersDocumentTransformer>();
    options.AddOperationTransformer<GymContractTransformer>();
    options.AddSchemaTransformer<GymLocalValueSchemaTransformer>();
    options.AddSchemaTransformer<NumericSchemaTransformer>();
    options.AddSchemaTransformer<TimestampSchemaTransformer>();
    options.AddSchemaTransformer<EnumNullSchemaTransformer>();
});
builder.Services.AddProblemDetails();
builder.Services.AddApplication();
builder.Services.AddHttpContextAccessor();
builder.Services.AddInfrastructure(builder.Configuration);

// Registered AFTER AddInfrastructure on purpose: Infrastructure's NullNotificationPusher and
// NullSessionRevocationSignal are the defaults for non-API hosts, and the last registration
// wins — these are the overrides that actually push over SignalR, broadcast to clients and
// abort live hub connections. Registering earlier would silently lose to the Null defaults.
builder.Services.AddScoped<INotificationPusher, SignalRNotificationPusher>();
builder.Services.AddScoped<ISessionRevocationSignal, SignalRSessionRevocationSignal>();
builder.Services.AddSingleton<GymGroupConnections>();
builder.Services.AddScoped<IChatEventPublisher, SignalRChatEventPublisher>();
builder.Services.AddScoped<IMediaEventPublisher, SignalRMediaEventPublisher>();
builder.Services.AddScoped<IGymGroupEviction, SignalRGymGroupEviction>();

// Background jobs: Hangfire (PostgreSQL storage + server) and the SignalR publisher that overrides the
// Infrastructure no-op IJobRunEventPublisher (so it must also come after AddInfrastructure).
builder.Services.AddJobsEngine(builder.Configuration);

// JWT options are bound once and validated eagerly at host startup — every environment must
// supply a real signing key (Jwt__Key), never the committed development key or a placeholder.
builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .ValidateOnStart();
builder.Services.AddSingleton<IValidateOptions<JwtOptions>>(
    new JwtOptionsValidator(builder.Environment.IsDevelopment()));

builder.Services.Configure<PasswordPolicyOptions>(
    builder.Configuration.GetSection("PasswordPolicy"));

builder.Services.Configure<ImageProcessingOptions>(
    builder.Configuration.GetSection("ImageProcessing"));

builder.Services.Configure<FileStorageOptions>(
    builder.Configuration.GetSection("FileStorage"));

builder.Services.Configure<AppUrlOptions>(
    builder.Configuration.GetSection("App"));

builder.Services.Configure<EmailOptions>(
    builder.Configuration.GetSection("Email"));

builder.Services.Configure<StubOptions>(
    builder.Configuration.GetSection("Stubs"));

var maxFileSize = builder.Configuration.GetValue<long>("ImageProcessing:MaxFileSizeBytes", 5_242_880);
builder.Services.Configure<FormOptions>(o => o.MultipartBodyLengthLimit = maxFileSize);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer()
    .AddApiKeyAuthentication(); // Phase 13: only endpoints that name ApiKeyDefaults.BearerOrApiKeyScheme accept X-Api-Key

builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((options, jwtOptions) =>
    {
        var jwt = jwtOptions.Value;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwt.Key))
        };
        // SignalR: read bearer token from query string for WebSocket upgrades
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var token = context.Request.Query["access_token"].ToString();
                if (!string.IsNullOrEmpty(token) &&
                    (context.HttpContext.Request.Path.StartsWithSegments(NotificationHub.Path)
                     || context.HttpContext.Request.Path.StartsWithSegments(JobsHub.Path)))
                {
                    context.Token = token;
                }
                return Task.CompletedTask;
            },
            // AppSettings.TokensValidAfter — written by the platform-admin revoke-all-sessions
            // command. IAccessTokenCutoff serves it from a ~5s in-memory cache, so this costs
            // no database read per request. iat has whole-second precision and
            // AccessTokenCutoffRule compares at second granularity: a token minted in the same
            // second as the cutoff stays valid (that is what lets the command's own fresh
            // token through).
            OnTokenValidated = async context =>
            {
                DateTimeOffset? issuedAtUtc = null;
                if (context.SecurityToken is JwtSecurityToken jwt && jwt.IssuedAt != default)
                {
                    issuedAtUtc = new DateTimeOffset(DateTime.SpecifyKind(jwt.IssuedAt, DateTimeKind.Utc));
                }
                else if (long.TryParse(
                             context.Principal?.FindFirst(JwtRegisteredClaimNames.Iat)?.Value,
                             NumberStyles.Integer, CultureInfo.InvariantCulture, out var iatSeconds))
                {
                    issuedAtUtc = DateTimeOffset.FromUnixTimeSeconds(iatSeconds);
                }

                // A token without iat cannot be ordered against the cutoff — treat it as
                // the oldest possible issue time. With no cutoff stored this still passes
                // (a null cutoff revokes nothing); once revoke-all has run, every
                // pre-iat token is dead too.
                var cutoff = context.HttpContext.RequestServices.GetRequiredService<IAccessTokenCutoff>();
                if (await cutoff.IsRevokedAsync(issuedAtUtc ?? DateTimeOffset.MinValue, context.HttpContext.RequestAborted))
                {
                    context.Fail("Access token has been revoked.");
                }
            }
        };
    });

builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
builder.Services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();

builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins(allowedOrigins)
              .AllowCredentials()
              .AllowAnyHeader()
              .AllowAnyMethod());
});

builder.Services.AddRateLimiter(options =>
{
    // Partitioned per client IP: a single global bucket would let one attacker's requests
    // exhaust the budget for every other user (login, refresh, reset) — a trivial lockout DoS.
    options.AddPolicy("auth", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = builder.Configuration.GetValue("RateLimiting:Auth:PermitLimit", 10),
            Window = TimeSpan.FromSeconds(builder.Configuration.GetValue("RateLimiting:Auth:WindowSeconds", 60)),
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            QueueLimit = 0
        }));

    options.AddPolicy("mfa-send-code", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 3,
            Window = TimeSpan.FromMinutes(5),
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            QueueLimit = 0
        }));

    options.AddPolicy("mfa-verify", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1),
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            QueueLimit = 0
        }));

    // Endpoints that make the server send something to a third party (invite emails, notification fan-out incl. WhatsApp):
    // an authenticated caller can still burn provider credit or spam recipients, so they get a per-IP ceiling too.
    options.AddPolicy("outbound-send", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = builder.Configuration.GetValue("RateLimiting:OutboundSend:PermitLimit", 30),
            Window = TimeSpan.FromSeconds(builder.Configuration.GetValue("RateLimiting:OutboundSend:WindowSeconds", 60)),
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            QueueLimit = 0
        }));

    options.AddApiKeyRateLimit(builder.Configuration);
    options.AddJoinRateLimits();
    options.AddDirectoryRateLimit();

    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

var app = builder.Build();

// Fail fast on unsafe JWT settings — resolves the validated options eagerly so the app refuses
// to boot before the seeder runs or any request is served (ValidateOnStart alone only fires
// when the host starts, which is after the seeding block below).
_ = app.Services.GetRequiredService<IOptions<JwtOptions>>().Value;

// Behind a reverse proxy (staging: Caddy in deploy/staging/), the client IP and scheme arrive in
// X-Forwarded-* headers. Without this, the per-IP rate limits above would see the proxy's IP for
// every user. Only enable it when the API is reachable solely through that proxy — the headers
// are trusted from any upstream.
if (app.Configuration.GetValue("ForwardedHeaders:Enabled", false))
{
    var forwardedOptions = new ForwardedHeadersOptions
    {
        ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
        ForwardLimit = 1
    };
    forwardedOptions.KnownIPNetworks.Clear();
    forwardedOptions.KnownProxies.Clear();
    app.UseForwardedHeaders(forwardedOptions);
}

// OpenAPI + Swagger UI: on in Development; elsewhere only when Swagger:Enabled=true (never in Production).
// Staging (internet-facing) keeps it off unless Swagger:Enabled=true is set explicitly.
if (app.Configuration.GetValue("Swagger:Enabled", app.Environment.IsDevelopment()))
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Core API v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;

        if (exception is UnauthorizedAccessException)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Title = "Unauthorized.",
                Status = StatusCodes.Status401Unauthorized
            });
            return;
        }

        if (exception is Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException)
        {
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Title = "The record was changed by someone else. Reload and try again.",
                Status = StatusCodes.Status409Conflict
            });
            return;
        }

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Title = "An unexpected error occurred.",
            Status = StatusCodes.Status500InternalServerError
        });
    });
});

// The React client is served from wwwroot when a published build is there (see Spa/SpaHosting.cs).
var spa = SpaHosting.Detect(app.Environment);

if (!app.Environment.IsDevelopment())
{
    // Tells browsers to use https only for this host. Harmless behind a TLS-terminating proxy (the header only
    // matters on the https response the browser sees) and never sent in Development, where http is normal.
    app.UseHsts();
}

app.UseMiddleware<SecurityHeadersMiddleware>(spa.Enabled);
app.UseCors();

// Generates or forwards X-Correlation-Id and pushes it to Serilog LogContext
app.UseMiddleware<CorrelationIdMiddleware>();

app.UseSerilogRequestLogging(options =>
{
    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
    {
        if (httpContext.Items["CorrelationId"] is string correlationId)
            diagnosticContext.Set("CorrelationId", correlationId);

        var userId = httpContext.User.FindFirst("sub")?.Value;
        var workspaceId = httpContext.User.FindFirst("workspace_id")?.Value;

        if (userId is not null) diagnosticContext.Set("UserId", userId);
        if (workspaceId is not null) diagnosticContext.Set("WorkspaceId", workspaceId);
    };
});

app.UseStatusCodePages();
app.UseHttpsRedirection();
app.UseClientFiles(spa);
app.UseLocalUploads(); // FileStorage:Provider=Local only: serves BasePath at BaseUrl, .webp only (Spa/LocalUploadsHosting.cs)
app.UseAuthentication();

// After authentication: the join limits count signed-in callers per user. The other policies are per client address
// and do not read the user, so moving the limiter here changes only where a 429 sits in the pipeline.
app.UseRateLimiter();

// Runs after auth — pushes UserId and WorkspaceId from JWT claims into Serilog LogContext
app.UseMiddleware<UserContextEnrichmentMiddleware>();

app.UseAuthorization();

// Idempotency-Key for [Idempotent] POSTs (S0.11); after authorization so only authenticated callers reach the store
app.UseMiddleware<IdempotencyMiddleware>();
app.MapControllers();
app.MapHub<NotificationHub>(NotificationHub.Path);
app.MapHub<JobsHub>(JobsHub.Path);

// Liveness: is the process alive?
app.MapHealthChecks("/health", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = _ => false,
    ResultStatusCodes =
    {
        [HealthStatus.Healthy] = StatusCodes.Status200OK,
        [HealthStatus.Degraded] = StatusCodes.Status200OK,
        [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable
    }
});

// Readiness: can the process reach its dependencies?
app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
    ResultStatusCodes =
    {
        [HealthStatus.Healthy] = StatusCodes.Status200OK,
        [HealthStatus.Degraded] = StatusCodes.Status200OK,
        [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable
    }
});

// Client routes (/, /users/42): index.html for GET/HEAD only, never for API, health, docs or uploads paths.
app.MapClientFallback(spa);

// The first platform admin. Development falls back to the well-known dev credentials; every other
// environment must set Seed__AdminEmail and Seed__AdminPassword — a public staging/production
// server must never get the documented default password.
var seedAdminEmail = app.Configuration["Seed:AdminEmail"];
var seedAdminPassword = app.Configuration["Seed:AdminPassword"];
if (app.Environment.IsDevelopment())
{
    seedAdminEmail ??= Core.Infrastructure.Persistence.DatabaseSeeder.DevelopmentAdminEmail;
    seedAdminPassword ??= Core.Infrastructure.Persistence.DatabaseSeeder.DevelopmentAdminPassword;
}

if (string.IsNullOrWhiteSpace(seedAdminEmail) || string.IsNullOrWhiteSpace(seedAdminPassword))
{
    app.Logger.LogWarning(
        "Platform admin seeding skipped — set Seed__AdminEmail and Seed__AdminPassword to create the first platform admin.");
}
else
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<Core.Infrastructure.Persistence.CoreDbContext>();
    var hasher = scope.ServiceProvider.GetRequiredService<Core.Application.Common.Interfaces.IPasswordHasher>();
    await Core.Infrastructure.Persistence.DatabaseSeeder.SeedSuperAdminAsync(
        db, hasher, seedAdminEmail, seedAdminPassword);
}

// Feature switches that start off (never overwrites a value set on the platform page).
using (var scope = app.Services.CreateScope())
{
    await Core.Infrastructure.Persistence.DatabaseSeeder.SeedFeatureDefaultsAsync(
        scope.ServiceProvider.GetRequiredService<Core.Application.Common.Interfaces.Repositories.IFeatureSwitchRepository>());
}

// Demo world (S0.15B): only when Seed:DemoData=true AND Seed:DemoPassword is set, never in Production or under EF tooling.
await Core.Infrastructure.Persistence.Demo.DemoDataStartup.RunIfEnabledAsync(
    app.Services, app.Configuration, app.Environment.IsProduction(), app.Logger);

// One Hangfire recurring job per enabled JobDefinition row (after the database exists and is seeded).
await app.SyncJobSchedulesAsync();

app.Run();
