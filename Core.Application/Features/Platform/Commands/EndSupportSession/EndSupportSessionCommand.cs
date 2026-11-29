using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Platform.Commands.EndSupportSession;

/// <summary>Marks the end of the caller's support session in the audit log. The token is short-lived and not refreshable, so the client simply discards it.</summary>
public sealed record EndSupportSessionCommand : ICommand;
