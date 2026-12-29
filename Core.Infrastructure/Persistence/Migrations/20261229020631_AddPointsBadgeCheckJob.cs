using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261229020631_AddPointsBadgeCheckJob : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.InsertData(
            table: "JobDefinitions",
            columns: new[] { "Id", "CronExpression", "Description", "IsEnabled", "Key", "LogRetentionDays", "MaxLogLinesPerRun", "Name", "TimeZoneId" },
            values: new object[] { new Guid("00000000-0000-0000-0000-000000001975"), "30 5 * * *", "Run the badge rules for every active member and award the badges they now qualify for", true, "PointsBadgeCheck", 30, 5000, "Points badge check", "UTC" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            table: "JobDefinitions",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000001975"));
    }
}
