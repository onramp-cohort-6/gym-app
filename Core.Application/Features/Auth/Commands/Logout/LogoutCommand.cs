using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Auth.Commands.Logout;

public sealed record LogoutCommand(string? RefreshToken) : ICommand, IAllowDuringCredentialsChange, IAllowDuringEmailVerification;
