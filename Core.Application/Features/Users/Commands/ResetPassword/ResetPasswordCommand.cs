using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Users.Commands.ResetPassword;

[RequiresFeature(FeatureRegistry.Keys.Users)]
public sealed record ResetPasswordCommand(Guid UserId, string NewPassword) : ICommand;
