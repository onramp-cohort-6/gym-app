using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Options;
using Core.Application.Common.Validation;
using Core.Application.Features.Ai.Knowledge;
using Core.Infrastructure.Ai;

namespace Core.Infrastructure.Persistence.Demo;

/// <summary>
/// The only way the demo world starts with the application. It does nothing unless <c>Seed:DemoData</c> is exactly
/// <c>true</c>, never in Production, never while EF tooling loads the host, and never without a usable
/// <c>Seed:DemoPassword</c>. The password is read from configuration only: it is not defaulted, generated or logged.
/// </summary>
public static class DemoDataStartup
{
    public const string FlagKey = "Seed:DemoData";
    public const string PasswordKey = "Seed:DemoPassword";

    /// <summary>
    /// True when this process is the EF tooling host (<c>dotnet ef</c>), which builds the app to read the model and must
    /// never write demo data.
    /// </summary>
    public static bool IsDesignTimeHost()
    {
        var entry = System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name;
        return entry is "ef" or "dotnet-ef" or "ef.dll";
    }

    /// <summary>Why the demo seed must not run, or null when it may. Reasons never contain the password.</summary>
    public static string? WhyNotRun(IConfiguration configuration, bool isProduction, bool isDesignTime)
    {
        if (!string.Equals(configuration[FlagKey], "true", StringComparison.Ordinal))
            return null; // off: say nothing

        if (isProduction)
            return "Seed:DemoData is on in Production; demo data is never created there.";
        if (isDesignTime)
            return "Seed:DemoData is on but the EF tooling host is running; nothing is created.";

        var password = configuration[PasswordKey];
        if (string.IsNullOrWhiteSpace(password))
            return "Seed:DemoData is on but Seed:DemoPassword is not set; no demo users are created.";

        var policy = configuration.GetSection("PasswordPolicy").Get<PasswordPolicyOptions>() ?? new PasswordPolicyOptions();
        if (!MeetsPolicy(password, policy))
            return "Seed:DemoPassword does not meet the password policy; no demo users are created.";

        return string.Empty; // may run
    }

    /// <summary>Runs the seed when every gate allows it. Returns true when it ran.</summary>
    public static async Task<bool> RunIfEnabledAsync(
        IServiceProvider services, IConfiguration configuration, bool isProduction, ILogger logger, CancellationToken cancellationToken = default)
    {
        var verdict = WhyNotRun(configuration, isProduction, IsDesignTimeHost());
        if (verdict is null)
            return false;
        if (verdict.Length > 0)
        {
            logger.LogWarning("Demo data skipped: {Reason}", verdict);
            return false;
        }

        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CoreDbContext>();
        var tenant = scope.ServiceProvider.GetRequiredService<ITenantScope>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var now = DateTimeOffset.UtcNow;
        var result = await DemoDataSeeder.RunAsync(db, tenant, hasher, configuration[PasswordKey]!, now, logger, cancellationToken);
        logger.LogInformation("Demo data ready: {Created} rows created, {Existing} already there.", result.Created, result.AlreadyThere);
        await DemoBookingSeeder.RunAsync(db, tenant, now, logger, cancellationToken);
        await DemoSeedBSeeder.RunAsync(db, tenant, now, logger, cancellationToken);
        await DemoSeedBMembersSeeder.RunAsync(db, tenant, now, logger, cancellationToken);
        await DemoSeedBPartnersSeeder.RunAsync(db, tenant, now, logger, cancellationToken);
        var storage = scope.ServiceProvider.GetRequiredService<IMediaStorage>();
        await DemoSocialSeeder.RunAsync(db, tenant, storage, now, logger, cancellationToken);
        var openRouter = scope.ServiceProvider.GetRequiredService<IOptions<OpenRouterOptions>>().Value;
        var indexer = string.IsNullOrWhiteSpace(openRouter.ApiKey) ? null : scope.ServiceProvider.GetRequiredService<IKnowledgeIndexer>();
        await DemoKnowledgeChallengeSeeder.RunAsync(db, tenant, indexer, now, logger, cancellationToken);
        return true;
    }

    /// <summary>The same rules every other new password meets (<c>WithPasswordPolicy</c>), so the two cannot drift apart.</summary>
    private static bool MeetsPolicy(string password, PasswordPolicyOptions policy)
        => new PasswordValidator(policy).Validate(password).IsValid;

    private sealed class PasswordValidator : AbstractValidator<string>
    {
        public PasswordValidator(PasswordPolicyOptions policy) => RuleFor(p => p).WithPasswordPolicy(policy);
    }
}
