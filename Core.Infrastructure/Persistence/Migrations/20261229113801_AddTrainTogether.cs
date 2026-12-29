using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261229113801_AddTrainTogether : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "TrainTogetherRequests",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                RequesterUserId = table.Column<Guid>(type: "uuid", nullable: false),
                TargetUserId = table.Column<Guid>(type: "uuid", nullable: false),
                Message = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                SuggestedTime = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                RespondedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TrainTogetherRequests", x => x.Id);
                table.CheckConstraint("CK_TrainTogetherRequests_NotSelf", "\"RequesterUserId\" <> \"TargetUserId\"");
                table.ForeignKey(
                    name: "FK_TrainTogetherRequests_Users_RequesterUserId",
                    column: x => x.RequesterUserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_TrainTogetherRequests_Users_TargetUserId",
                    column: x => x.TargetUserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_TrainTogetherRequests_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Partnerships",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                UserAId = table.Column<Guid>(type: "uuid", nullable: false),
                UserBId = table.Column<Guid>(type: "uuid", nullable: false),
                ConversationId = table.Column<Guid>(type: "uuid", nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Active"),
                StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                EndedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                EndedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Partnerships", x => x.Id);
                table.CheckConstraint("CK_Partnerships_Ordered", "\"UserAId\" < \"UserBId\"");
                table.ForeignKey(
                    name: "FK_Partnerships_Conversations_ConversationId",
                    column: x => x.ConversationId,
                    principalTable: "Conversations",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Partnerships_TrainTogetherRequests_RequestId",
                    column: x => x.RequestId,
                    principalTable: "TrainTogetherRequests",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Partnerships_Users_EndedByUserId",
                    column: x => x.EndedByUserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Partnerships_Users_UserAId",
                    column: x => x.UserAId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Partnerships_Users_UserBId",
                    column: x => x.UserBId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Partnerships_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Partnerships_ActivePair",
            table: "Partnerships",
            columns: new[] { "WorkspaceId", "UserAId", "UserBId" },
            unique: true,
            filter: "\"Status\" = 'Active'");

        migrationBuilder.CreateIndex(
            name: "IX_Partnerships_ConversationId",
            table: "Partnerships",
            column: "ConversationId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Partnerships_EndedByUserId",
            table: "Partnerships",
            column: "EndedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Partnerships_RequestId",
            table: "Partnerships",
            column: "RequestId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Partnerships_UserAId",
            table: "Partnerships",
            column: "UserAId");

        migrationBuilder.CreateIndex(
            name: "IX_Partnerships_UserBId",
            table: "Partnerships",
            column: "UserBId");

        migrationBuilder.CreateIndex(
            name: "IX_TrainTogetherRequests_OpenPair",
            table: "TrainTogetherRequests",
            columns: new[] { "WorkspaceId", "RequesterUserId", "TargetUserId" },
            unique: true,
            filter: "\"Status\" = 'Pending'");

        migrationBuilder.CreateIndex(
            name: "IX_TrainTogetherRequests_RequesterUserId_WorkspaceId_Status",
            table: "TrainTogetherRequests",
            columns: new[] { "RequesterUserId", "WorkspaceId", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_TrainTogetherRequests_TargetUserId_WorkspaceId_Status",
            table: "TrainTogetherRequests",
            columns: new[] { "TargetUserId", "WorkspaceId", "Status" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Partnerships");

        migrationBuilder.DropTable(
            name: "TrainTogetherRequests");
    }
}
