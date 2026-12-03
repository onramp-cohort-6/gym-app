namespace Core.Application.Common.Interfaces;

public sealed record JobCronDescriptionResult(
    bool IsValid,
    string? Description,
    IReadOnlyList<DateTimeOffset> NextOccurrences,
    string? ErrorCode,
    string? ErrorMessage);

public interface IJobCronService
{
    JobCronDescriptionResult Describe(string cronExpression, string timeZoneId, DateTimeOffset nowUtc, int take = 5);
}
