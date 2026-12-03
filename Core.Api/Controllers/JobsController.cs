using Core.Api.Common.Mapping;
using Core.Application.Features.Jobs.Commands.TriggerJob;
using Core.Application.Features.Jobs.Commands.UpdateJobSchedule;
using Core.Application.Features.Jobs.Queries.DescribeCron;
using Core.Application.Features.Jobs.Queries.ExportJobRunLogs;
using Core.Application.Features.Jobs.Queries.GetJob;
using Core.Application.Features.Jobs.Queries.GetJobRun;
using Core.Application.Features.Jobs.Queries.GetJobRunLogs;
using Core.Application.Features.Jobs.Queries.GetJobRuns;
using Core.Application.Features.Jobs.Queries.GetJobs;
using Core.Domain.Jobs;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text;

namespace Core.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/jobs")]
public sealed class JobsController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] DateTimeOffset? from, [FromQuery] DateTimeOffset? to, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new GetJobsQuery(from, to), cancellationToken));

    [HttpGet("{key}")]
    public async Task<IActionResult> GetByKey(string key, [FromQuery] DateTimeOffset? from, [FromQuery] DateTimeOffset? to, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new GetJobQuery(key, from, to), cancellationToken));

    [HttpPut("{key}/schedule")]
    public async Task<IActionResult> UpdateSchedule(string key, [FromBody] UpdateJobScheduleRequest request, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(
            new UpdateJobScheduleCommand(
                key,
                request.CronExpression,
                request.TimeZoneId,
                request.IsEnabled,
                request.LogRetentionDays,
                request.MaxLogLinesPerRun), cancellationToken));

    [HttpPost("cron/describe")]
    public async Task<IActionResult> DescribeCron([FromBody] DescribeCronRequest request, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new DescribeCronQuery(request.CronExpression, request.TimeZoneId), cancellationToken));

    [HttpGet("{key}/runs")]
    public async Task<IActionResult> Runs(string key, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        [FromQuery] JobRunStatus? status = null, [FromQuery] DateTimeOffset? from = null, [FromQuery] DateTimeOffset? to = null, CancellationToken cancellationToken = default)
        => this.ToActionResult(await mediator.Send(new GetJobRunsQuery(key, page, pageSize, status, from, to), cancellationToken));

    [HttpGet("runs/{runId:guid}")]
    public async Task<IActionResult> RunById(Guid runId, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new GetJobRunQuery(runId), cancellationToken));

    [HttpGet("runs/{runId:guid}/logs")]
    public async Task<IActionResult> RunLogs(Guid runId, [FromQuery] long afterSequence = 0, [FromQuery] int take = 500, [FromQuery] JobLogLevel? minLevel = null,
        CancellationToken cancellationToken = default)
        => this.ToActionResult(await mediator.Send(new GetJobRunLogsQuery(runId, afterSequence, take, minLevel), cancellationToken));

    [HttpGet("runs/{runId:guid}/logs/export")]
    public async Task<IActionResult> ExportRunLogs(Guid runId, [FromQuery] JobLogLevel? minLevel = null, CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new ExportJobRunLogsQuery(runId, minLevel), cancellationToken);
        if (!result.IsSuccess) return this.ToActionResult(result);
        return File(Encoding.UTF8.GetBytes(result.Value!.Content), "text/plain", $"job-{result.Value.JobKey}-{result.Value.RunId}.log");
    }

    [HttpPost("{key}/trigger")]
    public async Task<IActionResult> Trigger(string key, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new TriggerJobCommand(key), cancellationToken));

    public sealed record UpdateJobScheduleRequest(
        string CronExpression,
        string TimeZoneId,
        bool IsEnabled,
        int LogRetentionDays,
        int MaxLogLinesPerRun);

    public sealed record DescribeCronRequest(string CronExpression, string TimeZoneId);
}
