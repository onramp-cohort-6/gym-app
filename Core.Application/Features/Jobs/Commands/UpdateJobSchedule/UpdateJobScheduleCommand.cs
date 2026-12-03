using Core.Application.Common.Cqrs;
using Core.Application.Features.Jobs.Common;

namespace Core.Application.Features.Jobs.Commands.UpdateJobSchedule;

public sealed record UpdateJobScheduleCommand(
    string Key,
    string CronExpression,
    string TimeZoneId,
    bool IsEnabled,
    int LogRetentionDays,
    int MaxLogLinesPerRun) : ICommand<JobDetailResponse>;
