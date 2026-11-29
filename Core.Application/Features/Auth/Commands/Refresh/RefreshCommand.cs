using Core.Application.Common.Cqrs;
using Core.Application.Features.Auth.Queries.Login;

namespace Core.Application.Features.Auth.Commands.Refresh;

public sealed record RefreshCommand(string? RefreshToken) : ICommand<AuthTokenResponse>, IAllowDuringCredentialsChange, IAllowDuringEmailVerification;
