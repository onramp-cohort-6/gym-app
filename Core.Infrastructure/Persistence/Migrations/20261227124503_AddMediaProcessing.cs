using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261227124503_AddMediaProcessing : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "LockedUntil",
            table: "MediaAssets",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.InsertData(
            table: "JobDefinitions",
            columns: new[] { "Id", "CronExpression", "Description", "IsEnabled", "Key", "LogRetentionDays", "MaxLogLinesPerRun", "Name", "TimeZoneId" },
            values: new object[] { new Guid("00000000-0000-0000-0000-000000001970"), "* * * * *", "Validate and re-encode uploaded images, retry storage failures, and fail uploads that were never finished", true, "MediaProcessing", 7, 5000, "Media processing", "UTC" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            table: "JobDefinitions",
            keyColumn: "Id",
            keyValue: new Guid("00000000-0000-0000-0000-000000001970"));

        migrationBuilder.DropColumn(
            name: "LockedUntil",
            table: "MediaAssets");
    }
}
