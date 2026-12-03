using Core.Application.Common.Cqrs;
using Core.Application.Features.Jobs.Common;

namespace Core.Application.Features.Jobs.Commands.TriggerJob;

public sealed record TriggerJobCommand(string Key) : ICommand<TriggerJobResponse>;
