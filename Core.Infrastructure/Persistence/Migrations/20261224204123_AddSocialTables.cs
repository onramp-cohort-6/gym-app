using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261224204123_AddSocialTables : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Posts",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                AuthorUserId = table.Column<Guid>(type: "uuid", nullable: false),
                Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Caption = table.Column<string>(type: "text", nullable: true),
                MediaAssetId = table.Column<Guid>(type: "uuid", nullable: true),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                HiddenReason = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                LikeCount = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                CommentCount = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                ViewCount = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Posts", x => x.Id);
                table.ForeignKey(
                    name: "FK_Posts_MediaAssets_MediaAssetId",
                    column: x => x.MediaAssetId,
                    principalTable: "MediaAssets",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Posts_Users_AuthorUserId",
                    column: x => x.AuthorUserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Posts_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Comments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                PostId = table.Column<Guid>(type: "uuid", nullable: false),
                AuthorUserId = table.Column<Guid>(type: "uuid", nullable: false),
                ParentCommentId = table.Column<Guid>(type: "uuid", nullable: true),
                Body = table.Column<string>(type: "text", nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Published"),
                LikeCount = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                ReplyCount = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                MediaAssetId = table.Column<Guid>(type: "uuid", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Comments", x => x.Id);
                table.ForeignKey(
                    name: "FK_Comments_Comments_ParentCommentId",
                    column: x => x.ParentCommentId,
                    principalTable: "Comments",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Comments_MediaAssets_MediaAssetId",
                    column: x => x.MediaAssetId,
                    principalTable: "MediaAssets",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Comments_Posts_PostId",
                    column: x => x.PostId,
                    principalTable: "Posts",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Comments_Users_AuthorUserId",
                    column: x => x.AuthorUserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Comments_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "PostLikes",
            columns: table => new
            {
                PostId = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PostLikes", x => new { x.PostId, x.UserId });
                table.ForeignKey(
                    name: "FK_PostLikes_Posts_PostId",
                    column: x => x.PostId,
                    principalTable: "Posts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_PostLikes_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_PostLikes_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "StoryViews",
            columns: table => new
            {
                PostId = table.Column<Guid>(type: "uuid", nullable: false),
                ViewerUserId = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                ViewedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StoryViews", x => new { x.PostId, x.ViewerUserId });
                table.ForeignKey(
                    name: "FK_StoryViews_Posts_PostId",
                    column: x => x.PostId,
                    principalTable: "Posts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_StoryViews_Users_ViewerUserId",
                    column: x => x.ViewerUserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_StoryViews_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "CommentLikes",
            columns: table => new
            {
                CommentId = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CommentLikes", x => new { x.CommentId, x.UserId });
                table.ForeignKey(
                    name: "FK_CommentLikes_Comments_CommentId",
                    column: x => x.CommentId,
                    principalTable: "Comments",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_CommentLikes_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_CommentLikes_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Messages_ReplyToStoryId",
            table: "Messages",
            column: "ReplyToStoryId");

        migrationBuilder.CreateIndex(
            name: "IX_CommentLikes_UserId",
            table: "CommentLikes",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_CommentLikes_WorkspaceId",
            table: "CommentLikes",
            column: "WorkspaceId");

        migrationBuilder.CreateIndex(
            name: "IX_Comments_AuthorUserId",
            table: "Comments",
            column: "AuthorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Comments_MediaAssetId",
            table: "Comments",
            column: "MediaAssetId");

        migrationBuilder.CreateIndex(
            name: "IX_Comments_ParentCommentId",
            table: "Comments",
            column: "ParentCommentId");

        migrationBuilder.CreateIndex(
            name: "IX_Comments_PostId_CreatedAt_Id",
            table: "Comments",
            columns: new[] { "PostId", "CreatedAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_Comments_WorkspaceId",
            table: "Comments",
            column: "WorkspaceId");

        migrationBuilder.CreateIndex(
            name: "IX_PostLikes_UserId",
            table: "PostLikes",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_PostLikes_WorkspaceId",
            table: "PostLikes",
            column: "WorkspaceId");

        migrationBuilder.CreateIndex(
            name: "IX_Posts_AuthorUserId",
            table: "Posts",
            column: "AuthorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Posts_ExpiresAt",
            table: "Posts",
            column: "ExpiresAt",
            filter: "\"Status\" = 'Published' AND \"ExpiresAt\" IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Posts_MediaAssetId",
            table: "Posts",
            column: "MediaAssetId",
            unique: true,
            filter: "\"MediaAssetId\" IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Posts_WorkspaceId_Status_CreatedAt_Id",
            table: "Posts",
            columns: new[] { "WorkspaceId", "Status", "CreatedAt", "Id" },
            descending: new[] { false, false, true, true });

        migrationBuilder.CreateIndex(
            name: "IX_StoryViews_ViewerUserId",
            table: "StoryViews",
            column: "ViewerUserId");

        migrationBuilder.CreateIndex(
            name: "IX_StoryViews_WorkspaceId",
            table: "StoryViews",
            column: "WorkspaceId");

        migrationBuilder.AddForeignKey(
            name: "FK_Messages_Posts_ReplyToStoryId",
            table: "Messages",
            column: "ReplyToStoryId",
            principalTable: "Posts",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_ReportCases_Comments_CommentId",
            table: "ReportCases",
            column: "CommentId",
            principalTable: "Comments",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_ReportCases_Posts_PostId",
            table: "ReportCases",
            column: "PostId",
            principalTable: "Posts",
            principalColumn: "Id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Messages_Posts_ReplyToStoryId",
            table: "Messages");

        migrationBuilder.DropForeignKey(
            name: "FK_ReportCases_Comments_CommentId",
            table: "ReportCases");

        migrationBuilder.DropForeignKey(
            name: "FK_ReportCases_Posts_PostId",
            table: "ReportCases");

        migrationBuilder.DropTable(
            name: "CommentLikes");

        migrationBuilder.DropTable(
            name: "PostLikes");

        migrationBuilder.DropTable(
            name: "StoryViews");

        migrationBuilder.DropTable(
            name: "Comments");

        migrationBuilder.DropTable(
            name: "Posts");

        migrationBuilder.DropIndex(
            name: "IX_Messages_ReplyToStoryId",
            table: "Messages");
    }
}
