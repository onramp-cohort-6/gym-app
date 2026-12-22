using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261220174419_AddIdempotencyRecords : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "IdempotencyRecords",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                Route = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                Key = table.Column<Guid>(type: "uuid", nullable: false),
                RequestHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                State = table.Column<int>(type: "integer", nullable: false),
                ResponseStatus = table.Column<int>(type: "integer", nullable: true),
                ResponseContentType = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                ResponseBody = table.Column<byte[]>(type: "bytea", nullable: true),
                StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                LockedUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_IdempotencyRecords", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_IdempotencyRecords_ExpiresAt",
            table: "IdempotencyRecords",
            column: "ExpiresAt");

        migrationBuilder.CreateIndex(
            name: "IX_IdempotencyRecords_UserId_WorkspaceId_Route_Key",
            table: "IdempotencyRecords",
            columns: new[] { "UserId", "WorkspaceId", "Route", "Key" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "IdempotencyRecords");
    }
}
