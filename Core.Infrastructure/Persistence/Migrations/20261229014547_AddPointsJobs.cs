using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261229014547_AddPointsJobs : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.InsertData(
            table: "JobDefinitions",
            columns: new[] { "Id", "CronExpression", "Description", "IsEnabled", "Key", "LogRetentionDays", "MaxLogLinesPerRun", "Name", "TimeZoneId" },
            values: new object[,]
            {
                { new Guid("00000000-0000-0000-0000-000000001971"), "30 3 * * *", "Count every finished gym-local week into the members' streaks: 0 visits resets, 1 or 2 keep, 3 or more add 1", true, "PointsWeeklyStreak", 30, 5000, "Points weekly streaks", "UTC" },
                { new Guid("00000000-0000-0000-0000-000000001972"), "0 4 * * *", "Pay the Comeback14 rule to members who return after 14 or more days away", true, "PointsComeback", 30, 5000, "Points comeback", "UTC" },
                { new Guid("00000000-0000-0000-0000-000000001973"), "30 4 * * *", "Store the ranking of each finished gym-local month as a leaderboard snapshot", true, "PointsMonthlyClose", 30, 5000, "Points monthly close", "UTC" },
                { new Guid("00000000-0000-0000-0000-000000001974"), "0 5 * * *", "Check that every member balance equals the sum of their ledger rows; fails the run when one differs", true, "PointsLedgerCheck", 30, 5000, "Points ledger check", "UTC" }
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            table: "JobDefinitions",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000001971"));

        migrationBuilder.DeleteData(
            table: "JobDefinitions",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000001972"));

        migrationBuilder.DeleteData(
            table: "JobDefinitions",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000001973"));

        migrationBuilder.DeleteData(
            table: "JobDefinitions",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000001974"));
    }
}
