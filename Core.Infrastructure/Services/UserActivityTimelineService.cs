using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces;
using Core.Domain.Activity;
using Core.Infrastructure.Persistence;

namespace Core.Infrastructure.Services;

public sealed class UserActivityTimelineService(CoreDbContext db) : IUserActivityTimelineService
{
    public async Task RecordAsync(
        Guid userId,
        string type,
        string? ticket,
        int status,
        string? comment,
        string? assignee,
        CancellationToken cancellationToken = default)
    {
        var todayDate = new DateTimeOffset(DateTime.UtcNow.Date, TimeSpan.Zero).ToUnixTimeSeconds();

        var group = await db.UserActivityGroups
            .FirstOrDefaultAsync(g => g.UserId == userId && g.Date == todayDate, cancellationToken);

        if (group is null)
        {
            group = new UserActivityGroup { Id = Guid.NewGuid(), UserId = userId, Date = todayDate };
            db.UserActivityGroups.Add(group);
        }

        db.UserActivityEvents.Add(new UserActivityEvent
        {
            Id = Guid.NewGuid(),
            GroupId = group.Id,
            Type = type,
            DateTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            Ticket = ticket,
            Status = status,
            Comment = comment,
            Assignee = assignee
        });

        await db.SaveChangesAsync(cancellationToken);
    }
}
