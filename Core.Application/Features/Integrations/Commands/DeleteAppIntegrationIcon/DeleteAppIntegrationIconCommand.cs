using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Integrations.Commands.DeleteAppIntegrationIcon;

public sealed record DeleteAppIntegrationIconCommand(Guid Id) : ICommand;
