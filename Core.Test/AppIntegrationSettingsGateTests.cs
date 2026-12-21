using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces;
using Core.Application.Features.Integrations.Commands.UpdateAppIntegration;
using Core.Application.Features.Integrations.Queries.GetAppIntegrations;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// The fail-closed gate on <c>UpdateAppIntegrationCommand.SettingsJson</c>: a write may only
/// store keys the row's seeded <c>SettingsSchemaJson</c> declares as <c>text</c>, and a rejected
/// write must leave the entire row — name, settings, encrypted secret, enabled state —
/// untouched. Secret-typed schema keys (apiKey, authToken, secretAccessKey, ...) can never be
/// written into the plaintext <c>SettingsJson</c> column, so a <c>GET</c> can never serialize a
/// submitted secret back out through <c>AppIntegrationResponse.SettingsJson</c>.
///
/// Each test seeds its own integration row (unique <c>Code</c>) so the migration-seeded
/// provider rows are never mutated and no <c>finally</c>-restore is needed.
/// </summary>
[Collection("Integration")]
public sealed class AppIntegrationSettingsGateTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    // Same shape as the seeded providers: a mix of text and secret descriptors.
    private const string MixedSchema =
        "[{\"key\":\"apiKey\",\"label\":\"API Key\",\"type\":\"secret\",\"required\":true}," +
        "{\"key\":\"defaultFrom\",\"label\":\"Default From\",\"type\":\"text\",\"required\":true}," +
        "{\"key\":\"defaultFromDisplayName\",\"label\":\"Default From Display Name\",\"type\":\"text\",\"required\":false}]";

    // ── Rejected writes save nothing ─────────────────────────────────────────

    [Fact]
    public async Task UpdateAppIntegration_secret_typed_key_is_rejected_and_saves_nothing()
    {
        var superAdmin = await SeedSuperAdminAsync();
        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var existingCiphertext = ctx.Get<IAppIntegrationSecretProtector>().Encrypt("existing-secret");
        var integration = await SeedIntegrationAsync(
            schemaJson: MixedSchema,
            settingsJson: "{\"defaultFrom\":\"old@test.local\"}",
            secretEncrypted: existingCiphertext,
            isEnabled: true);

        var result = await ctx.Sender.Send(new UpdateAppIntegrationCommand(
            Id: integration.Id,
            Name: "Mutated Name",
            Description: null,
            Category: null,
            IsEnabled: false,
            Secret: "brand-new-secret",
            SettingsJson: "{\"apiKey\":\"smuggled-plaintext-secret\"}"));

        Assert.False(result.IsSuccess);
        Assert.Equal("AppIntegration.InvalidSettings", result.Error.Code);

        // The whole command is rejected atomically — even the unrelated valid fields.
        await AssertRowUnchangedAsync(integration.Id, integration.Name,
            "{\"defaultFrom\":\"old@test.local\"}", existingCiphertext, expectedIsEnabled: true);
    }

    [Fact]
    public async Task UpdateAppIntegration_unknown_key_is_rejected_and_saves_nothing()
    {
        var superAdmin = await SeedSuperAdminAsync();
        var integration = await SeedIntegrationAsync(schemaJson: MixedSchema);

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(new UpdateAppIntegrationCommand(
            Id: integration.Id, Name: "Mutated Name", Description: null, Category: null,
            IsEnabled: true, Secret: null,
            SettingsJson: "{\"defaultFrom\":\"a@b.c\",\"notInSchema\":\"x\"}"));

        Assert.False(result.IsSuccess);
        Assert.Equal("AppIntegration.InvalidSettings", result.Error.Code);
        await AssertRowUnchangedAsync(integration.Id, integration.Name, null, null, expectedIsEnabled: false);
    }

    [Theory]
    [InlineData("{\"defaultFrom\":123}")]
    [InlineData("{\"defaultFrom\":null}")]
    [InlineData("{\"defaultFrom\":{\"nested\":\"object\"}}")]
    [InlineData("{\"defaultFrom\":[\"array\"]}")]
    [InlineData("{\"defaultFrom\":true}")]
    public async Task UpdateAppIntegration_non_string_value_is_rejected_and_saves_nothing(string settingsJson)
    {
        var superAdmin = await SeedSuperAdminAsync();
        var integration = await SeedIntegrationAsync(schemaJson: MixedSchema);

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(new UpdateAppIntegrationCommand(
            Id: integration.Id, Name: null, Description: null, Category: null,
            IsEnabled: null, Secret: null, SettingsJson: settingsJson));

        Assert.False(result.IsSuccess);
        Assert.Equal("AppIntegration.InvalidSettings", result.Error.Code);
        await AssertRowUnchangedAsync(integration.Id, integration.Name, null, null, expectedIsEnabled: false);
    }

    // ── Fail-closed on the schema itself ──────────────────────────────────────

    [Theory]
    [InlineData(null)]                                                       // no schema at all
    [InlineData("{\"key\":\"a\"}")]                                          // not an array
    [InlineData("[42]")]                                                     // non-object descriptor
    [InlineData("[{\"label\":\"No Key\",\"type\":\"text\"}]")]               // missing key
    [InlineData("[{\"key\":\"a\"}]")]                                        // missing type
    [InlineData("[{\"key\":\"a\",\"type\":\"checkbox\"}]")]                  // unknown type
    [InlineData("[{\"key\":\"a\",\"type\":\"text\"},{\"key\":\"a\",\"type\":\"text\"}]")] // duplicate key
    public async Task UpdateAppIntegration_fails_closed_when_schema_is_missing_or_incomplete(string? schemaJson)
    {
        var superAdmin = await SeedSuperAdminAsync();
        var integration = await SeedIntegrationAsync(schemaJson: schemaJson);

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(new UpdateAppIntegrationCommand(
            Id: integration.Id, Name: null, Description: null, Category: null,
            IsEnabled: null, Secret: null,
            SettingsJson: "{\"a\":\"value\"}"));

        Assert.False(result.IsSuccess);
        Assert.Equal("AppIntegration.InvalidSettings", result.Error.Code);
        await AssertRowUnchangedAsync(integration.Id, integration.Name, null, null, expectedIsEnabled: false);
    }

    // ── Malformed SettingsJson payloads ──────────────────────────────────────

    [Fact]
    public async Task UpdateAppIntegration_duplicate_key_in_submitted_object_is_rejected_and_saves_nothing()
    {
        var superAdmin = await SeedSuperAdminAsync();
        var integration = await SeedIntegrationAsync(schemaJson: MixedSchema);

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(new UpdateAppIntegrationCommand(
            Id: integration.Id, Name: "Mutated Name", Description: null, Category: null,
            IsEnabled: null, Secret: null,
            SettingsJson: "{\"defaultFrom\":\"a@test.local\",\"defaultFrom\":\"b@test.local\"}"));

        Assert.False(result.IsSuccess);
        Assert.Equal("AppIntegration.InvalidSettings", result.Error.Code);
        await AssertRowUnchangedAsync(integration.Id, integration.Name, null, null, expectedIsEnabled: false);
    }

    [Fact]
    public async Task UpdateAppIntegration_unparseable_settings_json_is_rejected_and_saves_nothing()
    {
        var superAdmin = await SeedSuperAdminAsync();
        var integration = await SeedIntegrationAsync(schemaJson: MixedSchema);

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(new UpdateAppIntegrationCommand(
            Id: integration.Id, Name: "Mutated Name", Description: null, Category: null,
            IsEnabled: null, Secret: null,
            SettingsJson: "{not json"));

        Assert.False(result.IsSuccess);
        // Rejected by the FluentValidation rule before the handler's gate runs — either way
        // nothing is written.
        Assert.Equal("Validation.Failed", result.Error.Code);
        await AssertRowUnchangedAsync(integration.Id, integration.Name, null, null, expectedIsEnabled: false);
    }

    [Theory]
    [InlineData("[\"a\"]")]     // JSON array, not an object
    [InlineData("\"text\"")]    // JSON string, not an object
    [InlineData("42")]          // JSON number, not an object
    public async Task UpdateAppIntegration_non_object_settings_json_is_rejected_and_saves_nothing(string settingsJson)
    {
        var superAdmin = await SeedSuperAdminAsync();
        var integration = await SeedIntegrationAsync(schemaJson: MixedSchema);

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(new UpdateAppIntegrationCommand(
            Id: integration.Id, Name: "Mutated Name", Description: null, Category: null,
            IsEnabled: null, Secret: null, SettingsJson: settingsJson));

        Assert.False(result.IsSuccess);
        Assert.Equal("Validation.Failed", result.Error.Code);
        await AssertRowUnchangedAsync(integration.Id, integration.Name, null, null, expectedIsEnabled: false);
    }

    // ── Accepted writes ───────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateAppIntegration_valid_text_settings_save_and_preserve_everything_else()
    {
        var superAdmin = await SeedSuperAdminAsync();
        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var existingCiphertext = ctx.Get<IAppIntegrationSecretProtector>().Encrypt("existing-secret");
        var integration = await SeedIntegrationAsync(
            schemaJson: MixedSchema,
            settingsJson: "{\"defaultFrom\":\"old@test.local\"}",
            secretEncrypted: existingCiphertext,
            isEnabled: true);

        var newSettings = "{\"defaultFrom\":\"new@test.local\",\"defaultFromDisplayName\":\"New Sender\"}";

        var result = await ctx.Sender.Send(new UpdateAppIntegrationCommand(
            Id: integration.Id, Name: null, Description: null, Category: null,
            IsEnabled: null, Secret: null, SettingsJson: newSettings));

        Assert.True(result.IsSuccess, result.Error?.Message);
        AssertJsonEqual(newSettings, result.Value!.SettingsJson);

        // Same row id, untouched secret + enabled state.
        Assert.Equal(integration.Id, result.Value.Id);
        await using var db = SeedDb();
        var row = await db.AppIntegrations.SingleAsync(i => i.Id == integration.Id);
        Assert.Equal(existingCiphertext, row.SecretEncrypted);
        Assert.True(row.IsEnabled);
        Assert.Equal(integration.Name, row.Name);

        // A subsequent GET returns the stored settings (jsonb may normalize whitespace).
        var list = await ctx.Sender.Send(new GetAppIntegrationsQuery());
        Assert.True(list.IsSuccess);
        AssertJsonEqual(newSettings, list.Value!.Single(i => i.Id == integration.Id).SettingsJson);
    }

    [Fact]
    public async Task GetAppIntegrations_never_exposes_a_newly_submitted_secret_via_settings_json()
    {
        var superAdmin = await SeedSuperAdminAsync();
        var integration = await SeedIntegrationAsync(schemaJson: MixedSchema);
        const string submittedSecret = "sk-live-plaintext-value-9876543210";

        // 1. The smuggle attempt — the secret-typed key inside SettingsJson is refused,
        //    so the plaintext can never land in the column a GET serializes.
        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var smuggle = await ctx.Sender.Send(new UpdateAppIntegrationCommand(
            Id: integration.Id, Name: null, Description: null, Category: null,
            IsEnabled: null, Secret: null,
            SettingsJson: $"{{\"apiKey\":\"{submittedSecret}\"}}"));
        Assert.False(smuggle.IsSuccess);

        // 2. The legitimate path — the Secret field stores it encrypted, and GET masks it.
        await using var ctx2 = As(superAdmin.Id, superAdmin.Email);
        var legitimate = await ctx2.Sender.Send(new UpdateAppIntegrationCommand(
            Id: integration.Id, Name: null, Description: null, Category: null,
            IsEnabled: null, Secret: submittedSecret,
            SettingsJson: "{\"defaultFrom\":\"sender@test.local\"}"));
        Assert.True(legitimate.IsSuccess, legitimate.Error?.Message);

        await using var getCtx = As(superAdmin.Id, superAdmin.Email);
        var list = await getCtx.Sender.Send(new GetAppIntegrationsQuery());
        Assert.True(list.IsSuccess);
        var response = list.Value!.Single(i => i.Id == integration.Id);

        Assert.DoesNotContain(submittedSecret, response.SettingsJson ?? string.Empty);
        Assert.NotNull(response.SecretMasked);
        Assert.StartsWith(submittedSecret[..5], response.SecretMasked);
        Assert.EndsWith("••••", response.SecretMasked);
        Assert.DoesNotContain(submittedSecret, response.SecretMasked);
    }

    /// <summary>
    /// A secret the size of a real Google service-account JSON key (the <c>firebase-push</c>
    /// secret, about 2,400 characters) is accepted and stored; the old 2,000-character limit
    /// refused every such key.
    /// </summary>
    [Fact]
    public async Task UpdateAppIntegration_accepts_a_service_account_sized_secret()
    {
        var superAdmin = await SeedSuperAdminAsync();
        var integration = await SeedIntegrationAsync(schemaJson: MixedSchema);
        var secret = "{\"type\":\"service_account\",\"private_key\":\"" + new string('k', 2400) + "\"}";

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(new UpdateAppIntegrationCommand(
            Id: integration.Id, Name: null, Description: null, Category: null,
            IsEnabled: null, Secret: secret, SettingsJson: null));

        Assert.True(result.IsSuccess, result.Error?.Message);
        await using var db = SeedDb();
        var row = await db.AppIntegrations.SingleAsync(i => i.Id == integration.Id);
        Assert.Equal(secret, ctx.Get<IAppIntegrationSecretProtector>().Decrypt(row.SecretEncrypted!));
    }

    /// <summary>
    /// A secret longer than <see cref="UpdateAppIntegrationCommandValidator.MaxSecretLength"/> is
    /// refused by validation and nothing is written.
    /// </summary>
    [Fact]
    public async Task UpdateAppIntegration_secret_over_the_limit_is_rejected_and_saves_nothing()
    {
        var superAdmin = await SeedSuperAdminAsync();
        var integration = await SeedIntegrationAsync(schemaJson: MixedSchema);

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(new UpdateAppIntegrationCommand(
            Id: integration.Id, Name: "Mutated Name", Description: null, Category: null,
            IsEnabled: null, Secret: new string('s', UpdateAppIntegrationCommandValidator.MaxSecretLength + 1),
            SettingsJson: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Validation.Failed", result.Error.Code);
        await AssertRowUnchangedAsync(integration.Id, integration.Name, null, null, expectedIsEnabled: false);
    }

    [Fact]
    public async Task UpdateAppIntegration_non_platform_admin_is_forbidden()
    {
        var user = await SeedUserAsync(isPlatformAdmin: false);
        var integration = await SeedIntegrationAsync(schemaJson: MixedSchema);

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new UpdateAppIntegrationCommand(
            Id: integration.Id, Name: null, Description: null, Category: null,
            IsEnabled: null, Secret: null,
            SettingsJson: "{\"apiKey\":\"x\"}"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Forbidden", result.Error.Code);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private async Task<AppIntegration> SeedIntegrationAsync(
        string? schemaJson, string? settingsJson = null,
        string? secretEncrypted = null, bool isEnabled = false)
    {
        var integration = new AppIntegration
        {
            Id = Guid.NewGuid(),
            Code = $"test-{Uid()}",
            Name = $"Test Integration {Uid()}",
            Description = "Seeded by AppIntegrationSettingsGateTests.",
            Category = "Test",
            IsEnabled = isEnabled,
            SecretEncrypted = secretEncrypted,
            SettingsSchemaJson = schemaJson,
            SettingsJson = settingsJson,
            CreatedAt = DateTimeOffset.UtcNow,
        };

        await using var db = SeedDb();
        db.AppIntegrations.Add(integration);
        await db.SaveChangesAsync();
        return integration;
    }

    /// <summary>
    /// Asserts a rejected write persisted nothing: name, settings, encrypted secret and
    /// enabled state all match the values seeded before the command ran.
    /// </summary>
    private async Task AssertRowUnchangedAsync(
        Guid id, string originalName, string? expectedSettings,
        string? expectedSecretEncrypted, bool expectedIsEnabled)
    {
        await using var db = SeedDb();
        var row = await db.AppIntegrations.SingleAsync(i => i.Id == id);
        Assert.NotEqual("Mutated Name", row.Name);
        Assert.Equal(originalName, row.Name);
        if (expectedSettings is null)
            Assert.Null(row.SettingsJson);
        else
            AssertJsonEqual(expectedSettings, row.SettingsJson);
        Assert.Equal(expectedSecretEncrypted, row.SecretEncrypted);
        Assert.Equal(expectedIsEnabled, row.IsEnabled);
    }

    /// <summary>jsonb round-trips with normalized whitespace — compare semantics, not bytes.</summary>
    private static void AssertJsonEqual(string expected, string? actual)
    {
        Assert.NotNull(actual);
        Assert.True(
            JsonNode.DeepEquals(JsonNode.Parse(expected), JsonNode.Parse(actual)),
            $"Expected: {expected}\nActual: {actual}");
    }

    private async Task<User> SeedUserAsync(bool isPlatformAdmin)
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId, Email = $"ig-{Uid()}@test.local", FirstName = "IG",
            PasswordHash = "x", IsPlatformAdmin = isPlatformAdmin, IsActive = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId },
        };

        await using var db = SeedDb();
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    private Task<User> SeedSuperAdminAsync() => SeedUserAsync(isPlatformAdmin: true);
}
