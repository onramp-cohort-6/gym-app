using Core.Domain.Common;

namespace Core.Domain.Identity;

/// <summary>
/// An app-wide, SuperAdmin-managed third-party provider config (e.g. Cloudflare for image
/// storage) — one row per provider, not per user. <see cref="Code"/> is the stable identity
/// application code keys off of; it is set only by a migration's <c>HasData</c> seed when the
/// feature that needs the provider ships, and is never accepted by any command/query DTO.
/// Every other field is SuperAdmin-editable via <c>IntegrationsController</c>.
/// </summary>
public sealed class AppIntegration : AuditableEntity
{
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string Description { get; set; } = null!;
    public string? Img { get; set; }
    public string Category { get; set; } = null!;

    /// <summary>Encrypted at rest via <c>IAppIntegrationSecretProtector</c> — never the plaintext value.</summary>
    public string? SecretEncrypted { get; set; }

    public bool IsEnabled { get; set; }

    /// <summary>
    /// Developer-defined field schema for this integration's non-secret settings (name, label,
    /// type, required) as a JSON array — seeded once via migration <c>HasData</c> alongside
    /// <see cref="Code"/> and immutable afterward. Drives a generic, integration-agnostic settings
    /// form on the frontend — never accepted by any command/query DTO, same rule as <see cref="Code"/>.
    /// </summary>
    public string? SettingsSchemaJson { get; set; }

    /// <summary>
    /// The admin-editable settings values described by <see cref="SettingsSchemaJson"/>, as a JSON
    /// object — written through <c>UpdateAppIntegrationCommand</c>. Holds only non-secret fields
    /// (e.g. a default from-address); anything sensitive belongs in <see cref="SecretEncrypted"/>
    /// instead, never here in plaintext.
    /// </summary>
    public string? SettingsJson { get; set; }
}
