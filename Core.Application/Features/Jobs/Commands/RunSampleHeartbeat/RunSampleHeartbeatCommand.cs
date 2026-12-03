using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Jobs.Commands.RunSampleHeartbeat;

/// <summary>Sample job body: logs a few lines and progress steps and returns the number of steps it ran.</summary>
public sealed record RunSampleHeartbeatCommand : ICommand<int>;
