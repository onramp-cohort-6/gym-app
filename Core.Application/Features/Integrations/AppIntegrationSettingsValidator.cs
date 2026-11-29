using System.Text.Json;

namespace Core.Application.Features.Integrations;

/// <summary>
/// Fail-closed gate between <c>UpdateAppIntegrationCommand.SettingsJson</c> and the stored
/// <see cref="Core.Domain.Identity.AppIntegration.SettingsJson"/> jsonb column.
///
/// Every key a SuperAdmin writes must resolve to a schema descriptor whose declared type is
/// <c>text</c>. Anything that cannot be proven safe rejects the whole update before a single
/// field is touched:
///   - the row carries no schema, or the schema is unparseable / not an array;
///   - a descriptor is incomplete (non-object, missing/empty <c>key</c>, missing <c>type</c>),
///     declares a type outside {text, secret}, or duplicates a key;
///   - the submitted object names a key the schema does not declare;
///   - the submitted value is not a JSON string;
///   - the submitted key is <c>secret</c>-typed — secrets only ever travel via the
///     <c>Secret</c> → <c>SecretEncrypted</c> path, so they can never be written into (and
///     later read back from) the plaintext SettingsJson column.
/// </summary>
internal static class AppIntegrationSettingsValidator
{
    public const string TextType = "text";
    public const string SecretType = "secret";

    public static bool TryValidate(string settingsJson, string? schemaJson, out string error)
    {
        if (!TryLoadKeyTypes(schemaJson, out var keyTypes, out error))
            return false;

        JsonDocument settings;
        try
        {
            settings = JsonDocument.Parse(settingsJson);
        }
        catch (JsonException)
        {
            error = "SettingsJson is not valid JSON.";
            return false;
        }

        using (settings)
        {
            if (settings.RootElement.ValueKind != JsonValueKind.Object)
            {
                error = "SettingsJson must be a JSON object.";
                return false;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in settings.RootElement.EnumerateObject())
            {
                if (!seen.Add(property.Name))
                {
                    error = $"SettingsJson key \"{property.Name}\" is duplicated.";
                    return false;
                }

                if (!keyTypes.TryGetValue(property.Name, out var type))
                {
                    error = $"SettingsJson key \"{property.Name}\" is not declared in the integration's settings schema.";
                    return false;
                }

                if (type == SecretType)
                {
                    error = $"SettingsJson key \"{property.Name}\" is secret-typed — submit secrets via the Secret field so they are stored encrypted, never in plaintext settings.";
                    return false;
                }

                if (property.Value.ValueKind != JsonValueKind.String)
                {
                    error = $"SettingsJson key \"{property.Name}\" must have a string value.";
                    return false;
                }
            }
        }

        error = string.Empty;
        return true;
    }

    /// <summary>
    /// Parses the seeded schema into a key → declared-type map. Fail-closed: a missing,
    /// malformed or incomplete schema rejects the write rather than guessing which settings
    /// are safe to store in plaintext.
    /// </summary>
    private static bool TryLoadKeyTypes(string? schemaJson, out Dictionary<string, string> keyTypes, out string error)
    {
        keyTypes = new Dictionary<string, string>(StringComparer.Ordinal);

        if (string.IsNullOrWhiteSpace(schemaJson))
        {
            error = "This integration declares no settings schema — SettingsJson writes are not allowed.";
            return false;
        }

        JsonElement root;
        try
        {
            using var doc = JsonDocument.Parse(schemaJson);
            root = doc.RootElement.Clone();
        }
        catch (JsonException)
        {
            error = "The integration's settings schema is not valid JSON.";
            return false;
        }

        if (root.ValueKind != JsonValueKind.Array)
        {
            error = "The integration's settings schema must be a JSON array of field descriptors.";
            return false;
        }

        var index = 0;
        foreach (var descriptor in root.EnumerateArray())
        {
            index++;
            if (descriptor.ValueKind != JsonValueKind.Object
                || !descriptor.TryGetProperty("key", out var keyProp)
                || keyProp.ValueKind != JsonValueKind.String
                || string.IsNullOrWhiteSpace(keyProp.GetString()))
            {
                error = $"The integration's settings schema descriptor #{index} is incomplete — every descriptor needs a non-empty string \"key\".";
                return false;
            }

            var key = keyProp.GetString()!;

            if (!descriptor.TryGetProperty("type", out var typeProp) || typeProp.ValueKind != JsonValueKind.String)
            {
                error = $"The integration's settings schema key \"{key}\" is missing a \"type\".";
                return false;
            }

            var type = typeProp.GetString()!;
            if (type is not (TextType or SecretType))
            {
                error = $"The integration's settings schema key \"{key}\" declares unknown type \"{type}\".";
                return false;
            }

            if (!keyTypes.TryAdd(key, type))
            {
                error = $"The integration's settings schema declares the key \"{key}\" more than once.";
                return false;
            }
        }

        error = string.Empty;
        return true;
    }
}
