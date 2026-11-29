using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Platform.Commands.CompleteSetup;

/// <summary>Platform admin: marks the first-run setup wizard as finished. Idempotent.</summary>
public sealed record CompleteSetupCommand : ICommand;
