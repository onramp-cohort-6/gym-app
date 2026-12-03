using System.Text.Json;
using Core.Api.Common.Serialization;
using Core.Api.Hubs;
using Core.Application.Common.Interfaces;
using Core.Domain.Jobs;
using Microsoft.AspNetCore.SignalR;

namespace Core.Api.Services;

public sealed class SignalRJobRunEventPublisher(IHubContext<JobsHub> hubContext) : IJobRunEventPublisher
{
    // The REST API formats every DateTimeOffset as ddMMyyyy HH:mm:ss (UTC), and the client merges these hub
    // events into the run state it loaded over REST. The starter's SignalR protocol has no such converter (the
    // notification hub is unchanged), so job payloads are serialized here with it and sent as JSON elements.
    private static readonly JsonSerializerOptions PayloadOptions = CreatePayloadOptions();

    private static JsonSerializerOptions CreatePayloadOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new DateTimeOffsetFormatConverter());
        return options;
    }

    public async Task StatusChangedAsync(Guid runId, string jobKey, JobRunStatus status, DateTimeOffset? startedAt, DateTimeOffset? completedAt, string? error, CancellationToken cancellationToken = default)
    {
        var payload = JsonSerializer.SerializeToElement(new
        {
            runId,
            jobKey,
            status,
            startedAt,
            completedAt,
            error
        }, PayloadOptions);
        await hubContext.Clients.Group($"run:{runId}").SendAsync("job.run.status", payload, cancellationToken);
        await hubContext.Clients.Group("jobs").SendAsync("job.run.status", payload, cancellationToken);
    }

    public async Task ProgressChangedAsync(Guid runId, int? progressPercent, int? processedItems, int? totalItems, string? progressMessage, CancellationToken cancellationToken = default)
    {
        var payload = JsonSerializer.SerializeToElement(new
        {
            runId,
            progressPercent,
            processedItems,
            totalItems,
            progressMessage
        }, PayloadOptions);
        await hubContext.Clients.Group($"run:{runId}").SendAsync("job.run.progress", payload, cancellationToken);
        await hubContext.Clients.Group("jobs").SendAsync("job.run.progress", payload, cancellationToken);
    }

    public Task LogsAppendedAsync(Guid runId, IReadOnlyList<JobRunLogEventItem> items, CancellationToken cancellationToken = default)
    {
        var payload = JsonSerializer.SerializeToElement(new { runId, items }, PayloadOptions);
        return hubContext.Clients.Group($"run:{runId}").SendAsync("job.run.logs", payload, cancellationToken);
    }
}
