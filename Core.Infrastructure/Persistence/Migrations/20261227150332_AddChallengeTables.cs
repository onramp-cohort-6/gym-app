using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261227150332_AddChallengeTables : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Challenges",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                Title = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                Description = table.Column<string>(type: "text", nullable: false),
                Metric = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "CheckIns"),
                StartsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                EndsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Draft"),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                MediaAssetId = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Challenges", x => x.Id);
                table.CheckConstraint("CK_Challenges_EndsAt", "\"EndsAt\" > \"StartsAt\"");
                table.ForeignKey(
                    name: "FK_Challenges_MediaAssets_MediaAssetId",
                    column: x => x.MediaAssetId,
                    principalTable: "MediaAssets",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Challenges_Users_CreatedByUserId",
                    column: x => x.CreatedByUserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Challenges_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ChallengeParticipants",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                ChallengeId = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                JoinedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Score = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                FinalRank = table.Column<int>(type: "integer", nullable: true),
                RewardTransactionId = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ChallengeParticipants", x => x.Id);
                table.CheckConstraint("CK_ChallengeParticipants_FinalRank", "\"FinalRank\" IS NULL OR \"FinalRank\" >= 1");
                table.CheckConstraint("CK_ChallengeParticipants_Score", "\"Score\" >= 0");
                table.ForeignKey(
                    name: "FK_ChallengeParticipants_Challenges_ChallengeId",
                    column: x => x.ChallengeId,
                    principalTable: "Challenges",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_ChallengeParticipants_PointTransactions_RewardTransactionId",
                    column: x => x.RewardTransactionId,
                    principalTable: "PointTransactions",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_ChallengeParticipants_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_ChallengeParticipants_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ChallengeRewards",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                ChallengeId = table.Column<Guid>(type: "uuid", nullable: false),
                Rank = table.Column<int>(type: "integer", nullable: false),
                BonusPoints = table.Column<int>(type: "integer", nullable: false),
                BadgeId = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ChallengeRewards", x => x.Id);
                table.CheckConstraint("CK_ChallengeRewards_BonusPoints", "\"BonusPoints\" > 30");
                table.CheckConstraint("CK_ChallengeRewards_Rank", "\"Rank\" BETWEEN 1 AND 3");
                table.ForeignKey(
                    name: "FK_ChallengeRewards_Badges_BadgeId",
                    column: x => x.BadgeId,
                    principalTable: "Badges",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_ChallengeRewards_Challenges_ChallengeId",
                    column: x => x.ChallengeId,
                    principalTable: "Challenges",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ChallengeRewards_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ChallengeParticipants_ChallengeId_UserId",
            table: "ChallengeParticipants",
            columns: new[] { "ChallengeId", "UserId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ChallengeParticipants_RewardTransactionId",
            table: "ChallengeParticipants",
            column: "RewardTransactionId",
            unique: true,
            filter: "\"RewardTransactionId\" IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_ChallengeParticipants_UserId",
            table: "ChallengeParticipants",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_ChallengeParticipants_WorkspaceId",
            table: "ChallengeParticipants",
            column: "WorkspaceId");

        migrationBuilder.CreateIndex(
            name: "IX_ChallengeRewards_BadgeId",
            table: "ChallengeRewards",
            column: "BadgeId");

        migrationBuilder.CreateIndex(
            name: "IX_ChallengeRewards_ChallengeId_Rank",
            table: "ChallengeRewards",
            columns: new[] { "ChallengeId", "Rank" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ChallengeRewards_WorkspaceId",
            table: "ChallengeRewards",
            column: "WorkspaceId");

        migrationBuilder.CreateIndex(
            name: "IX_Challenges_CreatedByUserId",
            table: "Challenges",
            column: "CreatedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Challenges_MediaAssetId",
            table: "Challenges",
            column: "MediaAssetId");

        migrationBuilder.CreateIndex(
            name: "IX_Challenges_WorkspaceId_Status_EndsAt",
            table: "Challenges",
            columns: new[] { "WorkspaceId", "Status", "EndsAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ChallengeParticipants");

        migrationBuilder.DropTable(
            name: "ChallengeRewards");

        migrationBuilder.DropTable(
            name: "Challenges");
    }
}
