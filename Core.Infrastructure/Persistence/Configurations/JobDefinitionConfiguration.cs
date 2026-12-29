using Core.Domain.Jobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Core.Infrastructure.Persistence.Configurations;

public sealed class JobDefinitionConfiguration : IEntityTypeConfiguration<JobDefinition>
{
    public void Configure(EntityTypeBuilder<JobDefinition> builder)
    {
        builder.ToTable("JobDefinitions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Key).IsRequired().HasMaxLength(100);
        builder.HasIndex(x => x.Key).IsUnique();
        builder.Property(x => x.Name).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Description).IsRequired().HasMaxLength(500);
        builder.Property(x => x.CronExpression).IsRequired().HasMaxLength(100);
        builder.Property(x => x.TimeZoneId).IsRequired().HasMaxLength(100);
        builder.Property(x => x.IsEnabled).IsRequired().HasDefaultValue(true);
        builder.Property(x => x.LogRetentionDays).IsRequired().HasDefaultValue(45);
        builder.Property(x => x.MaxLogLinesPerRun).IsRequired().HasDefaultValue(20000);
        builder.HasData(
            new JobDefinition
            {
                Id = JobDefinition.JobRunLogRetentionId,
                Key = "JobRunLogRetention",
                Name = "Job log retention",
                Description = "Delete old per-run job logs based on each job's retention policy",
                CronExpression = "0 2 * * *",
                TimeZoneId = "UTC",
                IsEnabled = true,
                LogRetentionDays = 45,
                MaxLogLinesPerRun = 20000
            },
            new JobDefinition
            {
                Id = JobDefinition.SampleHeartbeatId,
                Key = "SampleHeartbeat",
                Name = "Sample heartbeat",
                Description = "Harmless sample job: writes a few log lines and progress steps so run logs can be inspected",
                CronExpression = "0 * * * *",
                TimeZoneId = "UTC",
                IsEnabled = true,
                LogRetentionDays = 45,
                MaxLogLinesPerRun = 20000
            },
            new JobDefinition
            {
                Id = JobDefinition.WebhookDeliveryDispatchId,
                Key = "WebhookDeliveryDispatch",
                Name = "Webhook delivery dispatch",
                Description = "Send outbound webhook deliveries that are due (retries with backoff) and purge old delivery records",
                CronExpression = "* * * * *",
                TimeZoneId = "UTC",
                IsEnabled = true,
                LogRetentionDays = 7,
                MaxLogLinesPerRun = 5000
            },
            new JobDefinition
            {
                Id = JobDefinition.NotificationOutboxDispatchId,
                Key = "NotificationOutboxDispatch",
                Name = "Notification outbox dispatch",
                Description = "Send WhatsApp notification messages that are due (retries with backoff), dead-letter exhausted ones and purge old outbox rows",
                CronExpression = "* * * * *",
                TimeZoneId = "UTC",
                IsEnabled = true,
                LogRetentionDays = 7,
                MaxLogLinesPerRun = 5000
            },
            new JobDefinition
            {
                Id = JobDefinition.MfaResetCompletionId,
                Key = "MfaResetCompletion",
                Name = "MFA reset completion",
                Description = "Apply self-service MFA resets whose waiting period has passed and that were not cancelled (clears every MFA method and recovery code, signs every session out) and purge old finished requests",
                CronExpression = "* * * * *",
                TimeZoneId = "UTC",
                IsEnabled = true,
                LogRetentionDays = 30,
                MaxLogLinesPerRun = 5000
            },
            new JobDefinition
            {
                Id = JobDefinition.DomainOutboxDispatchId,
                Key = "DomainOutboxDispatch",
                Name = "Domain outbox dispatch",
                Description = "Run due domain events through their registered handlers, retry failures with backoff, dead-letter exhausted ones and purge old processed events",
                CronExpression = "* * * * *",
                TimeZoneId = "UTC",
                IsEnabled = true,
                LogRetentionDays = 30,
                MaxLogLinesPerRun = 5000
            },
            new JobDefinition
            {
                Id = JobDefinition.MediaProcessingId,
                Key = "MediaProcessing",
                Name = "Media processing",
                Description = "Validate and re-encode uploaded images, retry storage failures, and fail uploads that were never finished",
                CronExpression = "* * * * *",
                TimeZoneId = "UTC",
                IsEnabled = true,
                LogRetentionDays = 7,
                MaxLogLinesPerRun = 5000
            },
            new JobDefinition
            {
                Id = JobDefinition.ComebackScanId,
                Key = "ComebackScan",
                Name = "Comeback scan",
                Description = "Find members who stopped coming, using each gym's Comeback rules, and add them to the list staff approve",
                CronExpression = "0 3 * * *",
                TimeZoneId = "UTC",
                IsEnabled = true,
                LogRetentionDays = 30,
                MaxLogLinesPerRun = 5000
            },
            new JobDefinition
            {
                Id = JobDefinition.SessionSeriesExtendId,
                Key = "SessionSeriesExtend",
                Name = "Weekly class series",
                Description = "Keep four weeks of sessions for every weekly series",
                CronExpression = "30 2 * * *",
                TimeZoneId = "UTC",
                IsEnabled = true,
                LogRetentionDays = 30,
                MaxLogLinesPerRun = 5000
            },
            new JobDefinition
            {
                Id = JobDefinition.BookingRemindersId,
                Key = "BookingReminders",
                Name = "Booking reminders",
                Description = "Remind members of an approved booking 24 hours and 1 hour before the start",
                CronExpression = "*/5 * * * *",
                TimeZoneId = "UTC",
                IsEnabled = true,
                LogRetentionDays = 7,
                MaxLogLinesPerRun = 5000
            },
            new JobDefinition
            {
                Id = JobDefinition.BookingNoShowId,
                Key = "BookingNoShow",
                Name = "Booking no-shows",
                Description = "After the day of a session, mark approved bookings without a check-in as no-show",
                CronExpression = "15 * * * *",
                TimeZoneId = "UTC",
                IsEnabled = true,
                LogRetentionDays = 30,
                MaxLogLinesPerRun = 5000
            },
            new JobDefinition
            {
                Id = JobDefinition.BookingExpireRequestsId,
                Key = "BookingExpireRequests",
                Name = "Expire booking requests",
                Description = "Reject booking requests that were not answered before the session started",
                CronExpression = "*/10 * * * *",
                TimeZoneId = "UTC",
                IsEnabled = true,
                LogRetentionDays = 7,
                MaxLogLinesPerRun = 5000
            },
            new JobDefinition
            {
                Id = JobDefinition.PointsWeeklyStreakId,
                Key = "PointsWeeklyStreak",
                Name = "Points weekly streaks",
                Description = "Count every finished gym-local week into the members' streaks: 0 visits resets, 1 or 2 keep, 3 or more add 1",
                CronExpression = "30 3 * * *",
                TimeZoneId = "UTC",
                IsEnabled = true,
                LogRetentionDays = 30,
                MaxLogLinesPerRun = 5000
            },
            new JobDefinition
            {
                Id = JobDefinition.PointsComebackId,
                Key = "PointsComeback",
                Name = "Points comeback",
                Description = "Pay the Comeback14 rule to members who return after 14 or more days away",
                CronExpression = "0 4 * * *",
                TimeZoneId = "UTC",
                IsEnabled = true,
                LogRetentionDays = 30,
                MaxLogLinesPerRun = 5000
            },
            new JobDefinition
            {
                Id = JobDefinition.PointsMonthlyCloseId,
                Key = "PointsMonthlyClose",
                Name = "Points monthly close",
                Description = "Store the ranking of each finished gym-local month as a leaderboard snapshot",
                CronExpression = "30 4 * * *",
                TimeZoneId = "UTC",
                IsEnabled = true,
                LogRetentionDays = 30,
                MaxLogLinesPerRun = 5000
            },
            new JobDefinition
            {
                Id = JobDefinition.PointsLedgerCheckId,
                Key = "PointsLedgerCheck",
                Name = "Points ledger check",
                Description = "Check that every member balance equals the sum of their ledger rows; fails the run when one differs",
                CronExpression = "0 5 * * *",
                TimeZoneId = "UTC",
                IsEnabled = true,
                LogRetentionDays = 30,
                MaxLogLinesPerRun = 5000
            },
            new JobDefinition
            {
                Id = JobDefinition.ShopReservationExpiryId,
                Key = "ShopReservationExpiry",
                Name = "Shop reservation expiry",
                Description = "Expire shop reservations whose valid time ran out, putting the stock and the points paid back",
                CronExpression = "*/5 * * * *",
                TimeZoneId = "UTC",
                IsEnabled = true,
                LogRetentionDays = 7,
                MaxLogLinesPerRun = 5000
            },
            new JobDefinition
            {
                Id = JobDefinition.PointsBadgeCheckId,
                Key = "PointsBadgeCheck",
                Name = "Points badge check",
                Description = "Run the badge rules for every active member and award the badges they now qualify for",
                CronExpression = "30 5 * * *",
                TimeZoneId = "UTC",
                IsEnabled = true,
                LogRetentionDays = 30,
                MaxLogLinesPerRun = 5000
            });
    }
}
