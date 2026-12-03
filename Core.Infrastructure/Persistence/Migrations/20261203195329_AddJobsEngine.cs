using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class AddJobsEngine : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "JobDefinitions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                CronExpression = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                TimeZoneId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                IsEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                LogRetentionDays = table.Column<int>(type: "integer", nullable: false, defaultValue: 45),
                MaxLogLinesPerRun = table.Column<int>(type: "integer", nullable: false, defaultValue: 20000)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_JobDefinitions", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "JobRuns",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                JobDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                ScheduledAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                TriggeredBy = table.Column<Guid>(type: "uuid", nullable: true),
                Error = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                ProgressPercent = table.Column<int>(type: "integer", nullable: true),
                ProgressMessage = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                ProcessedItems = table.Column<int>(type: "integer", nullable: true),
                TotalItems = table.Column<int>(type: "integer", nullable: true),
                LogCount = table.Column<int>(type: "integer", nullable: false, defaultValue: 0)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_JobRuns", x => x.Id);
                table.ForeignKey(
                    name: "FK_JobRuns_JobDefinitions_JobDefinitionId",
                    column: x => x.JobDefinitionId,
                    principalTable: "JobDefinitions",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "JobRunLogs",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                JobRunId = table.Column<Guid>(type: "uuid", nullable: false),
                Sequence = table.Column<long>(type: "bigint", nullable: false),
                Timestamp = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ElapsedMs = table.Column<long>(type: "bigint", nullable: false),
                Level = table.Column<int>(type: "integer", nullable: false),
                Message = table.Column<string>(type: "text", nullable: false),
                Source = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Data = table.Column<string>(type: "jsonb", nullable: true),
                Exception = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_JobRunLogs", x => x.Id);
                table.ForeignKey(
                    name: "FK_JobRunLogs_JobRuns_JobRunId",
                    column: x => x.JobRunId,
                    principalTable: "JobRuns",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.InsertData(
            table: "JobDefinitions",
            columns: new[] { "Id", "CronExpression", "Description", "IsEnabled", "Key", "LogRetentionDays", "MaxLogLinesPerRun", "Name", "TimeZoneId" },
            values: new object[,]
            {
                { new Guid("00000000-0000-0000-0000-000000001903"), "0 2 * * *", "Delete old per-run job logs based on each job's retention policy", true, "JobRunLogRetention", 45, 20000, "Job log retention", "UTC" },
                { new Guid("00000000-0000-0000-0000-000000001920"), "0 * * * *", "Harmless sample job: writes a few log lines and progress steps so run logs can be inspected", true, "SampleHeartbeat", 45, 20000, "Sample heartbeat", "UTC" }
            });

        migrationBuilder.CreateIndex(
            name: "IX_JobDefinitions_Key",
            table: "JobDefinitions",
            column: "Key",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_JobRunLogs_JobRunId_Level_Sequence",
            table: "JobRunLogs",
            columns: new[] { "JobRunId", "Level", "Sequence" });

        migrationBuilder.CreateIndex(
            name: "IX_JobRunLogs_JobRunId_Sequence",
            table: "JobRunLogs",
            columns: new[] { "JobRunId", "Sequence" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_JobRuns_JobDefinitionId_ScheduledAt",
            table: "JobRuns",
            columns: new[] { "JobDefinitionId", "ScheduledAt" });

        migrationBuilder.CreateIndex(
            name: "IX_JobRuns_JobDefinitionId_Status",
            table: "JobRuns",
            columns: new[] { "JobDefinitionId", "Status" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "JobRunLogs");

        migrationBuilder.DropTable(
            name: "JobRuns");

        migrationBuilder.DropTable(
            name: "JobDefinitions");
    }
}
