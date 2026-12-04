using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMfaResetRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MfaResetRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CancelTokenHash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CompletesAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LockedUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ResolvedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ResolvedReason = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MfaResetRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MfaResetRequests_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "JobDefinitions",
                columns: new[] { "Id", "CronExpression", "Description", "IsEnabled", "Key", "LogRetentionDays", "MaxLogLinesPerRun", "Name", "TimeZoneId" },
                values: new object[] { new Guid("00000000-0000-0000-0000-000000001950"), "* * * * *", "Apply self-service MFA resets whose waiting period has passed and that were not cancelled (clears every MFA method and recovery code, signs every session out) and purge old finished requests", true, "MfaResetCompletion", 30, 5000, "MFA reset completion", "UTC" });

            migrationBuilder.CreateIndex(
                name: "IX_MfaResetRequests_CancelTokenHash",
                table: "MfaResetRequests",
                column: "CancelTokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MfaResetRequests_Status_CompletesAt",
                table: "MfaResetRequests",
                columns: new[] { "Status", "CompletesAt" });

            migrationBuilder.CreateIndex(
                name: "IX_MfaResetRequests_UserId_Open",
                table: "MfaResetRequests",
                column: "UserId",
                unique: true,
                filter: "\"Status\" IN (1, 2)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MfaResetRequests");

            migrationBuilder.DeleteData(
                table: "JobDefinitions",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000001950"));
        }
    }
}
