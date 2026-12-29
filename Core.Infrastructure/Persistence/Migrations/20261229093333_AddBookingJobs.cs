using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261229093333_AddBookingJobs : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateOnly>(
            name: "GeneratedThrough",
            table: "SessionSeries",
            type: "date",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "Reminder1hFor",
            table: "Bookings",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "Reminder24hFor",
            table: "Bookings",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.InsertData(
            table: "JobDefinitions",
            columns: new[] { "Id", "CronExpression", "Description", "IsEnabled", "Key", "LogRetentionDays", "MaxLogLinesPerRun", "Name", "TimeZoneId" },
            values: new object[,]
            {
                { new Guid("00000000-0000-0000-0000-000000001990"), "30 2 * * *", "Keep four weeks of sessions for every weekly series", true, "SessionSeriesExtend", 30, 5000, "Weekly class series", "UTC" },
                { new Guid("00000000-0000-0000-0000-000000001991"), "*/5 * * * *", "Remind members of an approved booking 24 hours and 1 hour before the start", true, "BookingReminders", 7, 5000, "Booking reminders", "UTC" },
                { new Guid("00000000-0000-0000-0000-000000001992"), "15 * * * *", "After the day of a session, mark approved bookings without a check-in as no-show", true, "BookingNoShow", 30, 5000, "Booking no-shows", "UTC" },
                { new Guid("00000000-0000-0000-0000-000000001993"), "*/10 * * * *", "Reject booking requests that were not answered before the session started", true, "BookingExpireRequests", 7, 5000, "Expire booking requests", "UTC" }
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            table: "JobDefinitions",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000001990"));

        migrationBuilder.DeleteData(
            table: "JobDefinitions",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000001991"));

        migrationBuilder.DeleteData(
            table: "JobDefinitions",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000001992"));

        migrationBuilder.DeleteData(
            table: "JobDefinitions",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000001993"));

        migrationBuilder.DropColumn(
            name: "GeneratedThrough",
            table: "SessionSeries");

        migrationBuilder.DropColumn(
            name: "Reminder1hFor",
            table: "Bookings");

        migrationBuilder.DropColumn(
            name: "Reminder24hFor",
            table: "Bookings");
    }
}
