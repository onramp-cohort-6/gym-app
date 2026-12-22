using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261221133230_AddChatAndModerationTables : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Conversations",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                DirectKey = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Open"),
                ClosedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Conversations", x => x.Id);
                table.CheckConstraint("CK_Conversations_DirectKey", "(\"Type\" = 'Direct') = (\"DirectKey\" IS NOT NULL)");
                table.ForeignKey(
                    name: "FK_Conversations_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ConversationParticipants",
            columns: table => new
            {
                ConversationId = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                JoinedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                LastReadAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                IsMuted = table.Column<bool>(type: "boolean", nullable: false),
                LeftAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ConversationParticipants", x => new { x.ConversationId, x.UserId });
                table.ForeignKey(
                    name: "FK_ConversationParticipants_Conversations_ConversationId",
                    column: x => x.ConversationId,
                    principalTable: "Conversations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ConversationParticipants_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_ConversationParticipants_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Messages",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                ConversationId = table.Column<Guid>(type: "uuid", nullable: false),
                SenderUserId = table.Column<Guid>(type: "uuid", nullable: false),
                Body = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                ReplyToStoryId = table.Column<Guid>(type: "uuid", nullable: true),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Sent"),
                SentAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                DeletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Messages", x => x.Id);
                table.ForeignKey(
                    name: "FK_Messages_Conversations_ConversationId",
                    column: x => x.ConversationId,
                    principalTable: "Conversations",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Messages_Users_SenderUserId",
                    column: x => x.SenderUserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Messages_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ReportCases",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                TargetType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                PostId = table.Column<Guid>(type: "uuid", nullable: true),
                CommentId = table.Column<Guid>(type: "uuid", nullable: true),
                MessageId = table.Column<Guid>(type: "uuid", nullable: true),
                ReportedUserId = table.Column<Guid>(type: "uuid", nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Open"),
                ReportCount = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                FirstReportedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ResolvedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                ResolvedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ReportCases", x => x.Id);
                table.CheckConstraint("CK_ReportCases_ReportCount", "\"ReportCount\" >= 0");
                table.CheckConstraint("CK_ReportCases_Target", "num_nonnulls(\"PostId\", \"CommentId\", \"MessageId\") = 1 AND ((\"TargetType\" = 'Post' AND \"PostId\" IS NOT NULL) OR (\"TargetType\" = 'Comment' AND \"CommentId\" IS NOT NULL) OR (\"TargetType\" = 'Message' AND \"MessageId\" IS NOT NULL))");
                table.ForeignKey(
                    name: "FK_ReportCases_Messages_MessageId",
                    column: x => x.MessageId,
                    principalTable: "Messages",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_ReportCases_Users_ReportedUserId",
                    column: x => x.ReportedUserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_ReportCases_Users_ResolvedByUserId",
                    column: x => x.ResolvedByUserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_ReportCases_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ModerationActions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                CaseId = table.Column<Guid>(type: "uuid", nullable: false),
                ActionByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                Action = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ModerationActions", x => x.Id);
                table.ForeignKey(
                    name: "FK_ModerationActions_ReportCases_CaseId",
                    column: x => x.CaseId,
                    principalTable: "ReportCases",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ModerationActions_Users_ActionByUserId",
                    column: x => x.ActionByUserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_ModerationActions_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Reports",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                CaseId = table.Column<Guid>(type: "uuid", nullable: false),
                ReporterUserId = table.Column<Guid>(type: "uuid", nullable: false),
                Reason = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Details = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                ReportedTextCopy = table.Column<string>(type: "text", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Reports", x => x.Id);
                table.ForeignKey(
                    name: "FK_Reports_ReportCases_CaseId",
                    column: x => x.CaseId,
                    principalTable: "ReportCases",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Reports_Users_ReporterUserId",
                    column: x => x.ReporterUserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Reports_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ConversationParticipants_UserId_WorkspaceId",
            table: "ConversationParticipants",
            columns: new[] { "UserId", "WorkspaceId" });

        migrationBuilder.CreateIndex(
            name: "IX_ConversationParticipants_WorkspaceId",
            table: "ConversationParticipants",
            column: "WorkspaceId");

        migrationBuilder.CreateIndex(
            name: "IX_Conversations_WorkspaceId_DirectKey",
            table: "Conversations",
            columns: new[] { "WorkspaceId", "DirectKey" },
            unique: true,
            filter: "\"DirectKey\" IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Conversations_WorkspaceId_GymChannel",
            table: "Conversations",
            column: "WorkspaceId",
            unique: true,
            filter: "\"Type\" = 'GymChannel'");

        migrationBuilder.CreateIndex(
            name: "IX_Messages_ConversationId_SentAt",
            table: "Messages",
            columns: new[] { "ConversationId", "SentAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Messages_SenderUserId",
            table: "Messages",
            column: "SenderUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Messages_WorkspaceId",
            table: "Messages",
            column: "WorkspaceId");

        migrationBuilder.CreateIndex(
            name: "IX_ModerationActions_ActionByUserId",
            table: "ModerationActions",
            column: "ActionByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_ModerationActions_CaseId_CreatedAt",
            table: "ModerationActions",
            columns: new[] { "CaseId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_ModerationActions_WorkspaceId",
            table: "ModerationActions",
            column: "WorkspaceId");

        migrationBuilder.CreateIndex(
            name: "IX_ReportCases_CommentId",
            table: "ReportCases",
            column: "CommentId",
            unique: true,
            filter: "\"CommentId\" IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_ReportCases_MessageId",
            table: "ReportCases",
            column: "MessageId",
            unique: true,
            filter: "\"MessageId\" IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_ReportCases_PostId",
            table: "ReportCases",
            column: "PostId",
            unique: true,
            filter: "\"PostId\" IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_ReportCases_ReportedUserId",
            table: "ReportCases",
            column: "ReportedUserId");

        migrationBuilder.CreateIndex(
            name: "IX_ReportCases_ResolvedByUserId",
            table: "ReportCases",
            column: "ResolvedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_ReportCases_WorkspaceId_Status_FirstReportedAt",
            table: "ReportCases",
            columns: new[] { "WorkspaceId", "Status", "FirstReportedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Reports_CaseId_ReporterUserId",
            table: "Reports",
            columns: new[] { "CaseId", "ReporterUserId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Reports_ReporterUserId",
            table: "Reports",
            column: "ReporterUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Reports_WorkspaceId",
            table: "Reports",
            column: "WorkspaceId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ConversationParticipants");

        migrationBuilder.DropTable(
            name: "ModerationActions");

        migrationBuilder.DropTable(
            name: "Reports");

        migrationBuilder.DropTable(
            name: "ReportCases");

        migrationBuilder.DropTable(
            name: "Messages");

        migrationBuilder.DropTable(
            name: "Conversations");
    }
}
