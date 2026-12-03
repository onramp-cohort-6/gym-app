using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Jobs.Commands.RunJobRunLogRetention;

public sealed record RunJobRunLogRetentionCommand : ICommand<int>;
