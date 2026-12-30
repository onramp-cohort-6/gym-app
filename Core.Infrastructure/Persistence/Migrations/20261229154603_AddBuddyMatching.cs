using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Pgvector;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261229154603_AddBuddyMatching : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "BuddySuggestions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                SuggestedUserId = table.Column<Guid>(type: "uuid", nullable: false),
                Score = table.Column<decimal>(type: "numeric(5,4)", precision: 5, scale: 4, nullable: false),
                Explanation = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                SharedFactors = table.Column<string>(type: "jsonb", nullable: false, defaultValue: "[]"),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "New"),
                TraceId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BuddySuggestions", x => x.Id);
                table.CheckConstraint("CK_BuddySuggestions_NotSelf", "\"UserId\" <> \"SuggestedUserId\"");
                table.ForeignKey(
                    name: "FK_BuddySuggestions_Users_SuggestedUserId",
                    column: x => x.SuggestedUserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_BuddySuggestions_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_BuddySuggestions_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "MemberProfileVectors",
            columns: table => new
            {
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Embedding = table.Column<Vector>(type: "vector(1024)", nullable: false),
                ProfileHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MemberProfileVectors", x => new { x.WorkspaceId, x.UserId });
                table.ForeignKey(
                    name: "FK_MemberProfileVectors_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_MemberProfileVectors_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_BuddySuggestions_SuggestedUserId",
            table: "BuddySuggestions",
            column: "SuggestedUserId");

        migrationBuilder.CreateIndex(
            name: "IX_BuddySuggestions_UserId_Status_ExpiresAt",
            table: "BuddySuggestions",
            columns: new[] { "UserId", "Status", "ExpiresAt" });

        migrationBuilder.CreateIndex(
            name: "IX_BuddySuggestions_WorkspaceId_UserId_SuggestedUserId",
            table: "BuddySuggestions",
            columns: new[] { "WorkspaceId", "UserId", "SuggestedUserId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_MemberProfileVectors_UserId",
            table: "MemberProfileVectors",
            column: "UserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "BuddySuggestions");

        migrationBuilder.DropTable(
            name: "MemberProfileVectors");
    }
}
