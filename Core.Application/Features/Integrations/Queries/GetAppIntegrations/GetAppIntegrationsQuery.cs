using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Integrations.Queries.GetAppIntegrations;

public sealed record GetAppIntegrationsQuery : IQuery<IReadOnlyList<AppIntegrationResponse>>;

public sealed record AppIntegrationResponse(
    Guid Id,
    string Code,
    string Name,
    string Description,
    string? Img,
    string Category,
    bool IsEnabled,
    string? SecretMasked,
    string? SettingsSchemaJson,
    string? SettingsJson,
    bool HasSecret = false,
    bool SecretUnreadable = false);
