using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Platform.Commands.CreateAssistant;

/// <summary>
/// Platform admin creates a support user (never a platform admin). They get a Personal
/// organisation of their own to sign in with and must choose their own password at first sign-in;
/// they can enter other organisations only through their grants (<c>SetAssistantGrants</c>).
/// Needs an email, or a username when there is no email (S4b).
/// </summary>
public sealed record CreateAssistantCommand(
    string? Email,
    string? Username,
    string Password,
    string? FirstName,
    string? LastName) : ICommand<Guid>;
