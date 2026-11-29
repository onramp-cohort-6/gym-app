using Core.Application.Common.Cqrs;
using Core.Application.Features.Integrations.Queries.GetAppIntegrations;

namespace Core.Application.Features.Integrations.Commands.UpdateAppIntegration;

/// <summary>
/// Every field except <see cref="Id"/> is optional — omitted (<c>null</c>) fields are left
/// untouched, matching the patch-style convention used by <c>UpdatePhoneNumberCommand</c>.
/// There is no <c>Code</c> or <c>SettingsSchemaJson</c> property here by design — both are set
/// only by a migration's <c>HasData</c> seed and can never be changed via this command.
/// </summary>
public sealed record UpdateAppIntegrationCommand(
    Guid Id,
    string? Name,
    string? Description,
    string? Category,
    bool? IsEnabled,
    string? Secret,
    string? SettingsJson) : ICommand<AppIntegrationResponse>;
