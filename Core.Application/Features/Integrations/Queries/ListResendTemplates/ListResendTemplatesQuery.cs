using Core.Application.Common.Cqrs;
using Core.Application.Common.Interfaces;

namespace Core.Application.Features.Integrations.Queries.ListResendTemplates;

/// <summary>The templates published in the Resend account, for the Integrations page template picker. Platform admin only.</summary>
public sealed record ListResendTemplatesQuery(Guid IntegrationId) : IQuery<ResendTemplateList>;
