using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NpgsqlTypes;
using Pgvector;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261226212933_AddAiKnowledgeAssistantTables : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:PostgresExtension:citext", ",,")
            .Annotation("Npgsql:PostgresExtension:vector", ",,")
            .OldAnnotation("Npgsql:PostgresExtension:citext", ",,");

        migrationBuilder.CreateTable(
            name: "AiUsageLogs",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: true),
                Feature = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                PromptTokens = table.Column<int>(type: "integer", nullable: false),
                CompletionTokens = table.Column<int>(type: "integer", nullable: false),
                CostUsd = table.Column<decimal>(type: "numeric(18,8)", precision: 18, scale: 8, nullable: false),
                LatencyMs = table.Column<int>(type: "integer", nullable: false),
                Success = table.Column<bool>(type: "boolean", nullable: false),
                TraceId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AiUsageLogs", x => x.Id);
                table.ForeignKey(
                    name: "FK_AiUsageLogs_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_AiUsageLogs_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AssistantConversations",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Open"),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AssistantConversations", x => x.Id);
                table.ForeignKey(
                    name: "FK_AssistantConversations_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_AssistantConversations_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "KnowledgeDocuments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                SourceType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                MediaAssetId = table.Column<Guid>(type: "uuid", nullable: true),
                Content = table.Column<string>(type: "text", nullable: true),
                Language = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                ContentHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Draft"),
                IndexedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_KnowledgeDocuments", x => x.Id);
                table.ForeignKey(
                    name: "FK_KnowledgeDocuments_MediaAssets_MediaAssetId",
                    column: x => x.MediaAssetId,
                    principalTable: "MediaAssets",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_KnowledgeDocuments_Users_CreatedByUserId",
                    column: x => x.CreatedByUserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_KnowledgeDocuments_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AssistantMessages",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                ConversationId = table.Column<Guid>(type: "uuid", nullable: false),
                Role = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Content = table.Column<string>(type: "text", nullable: false),
                TopScore = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                Model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                PromptTokens = table.Column<int>(type: "integer", nullable: true),
                CompletionTokens = table.Column<int>(type: "integer", nullable: true),
                TraceId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AssistantMessages", x => x.Id);
                table.ForeignKey(
                    name: "FK_AssistantMessages_AssistantConversations_ConversationId",
                    column: x => x.ConversationId,
                    principalTable: "AssistantConversations",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_AssistantMessages_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "KnowledgeChunks",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                DocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                ChunkIndex = table.Column<int>(type: "integer", nullable: false),
                Content = table.Column<string>(type: "text", nullable: false),
                TokenCount = table.Column<int>(type: "integer", nullable: false),
                Embedding = table.Column<Vector>(type: "vector", nullable: false),
                EmbeddingModel = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                SearchText = table.Column<NpgsqlTsVector>(type: "tsvector", nullable: true, computedColumnSql: "to_tsvector('simple', \"Content\")", stored: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_KnowledgeChunks", x => x.Id);
                table.ForeignKey(
                    name: "FK_KnowledgeChunks_KnowledgeDocuments_DocumentId",
                    column: x => x.DocumentId,
                    principalTable: "KnowledgeDocuments",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_KnowledgeChunks_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "EscalationRequests",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                ConversationId = table.Column<Guid>(type: "uuid", nullable: false),
                RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                QuestionMessageId = table.Column<Guid>(type: "uuid", nullable: true),
                Reason = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Open"),
                AssignedToUserId = table.Column<Guid>(type: "uuid", nullable: true),
                DraftReply = table.Column<string>(type: "text", nullable: true),
                AnswerMessageId = table.Column<Guid>(type: "uuid", nullable: true),
                AnsweredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EscalationRequests", x => x.Id);
                table.ForeignKey(
                    name: "FK_EscalationRequests_AssistantConversations_ConversationId",
                    column: x => x.ConversationId,
                    principalTable: "AssistantConversations",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_EscalationRequests_AssistantMessages_AnswerMessageId",
                    column: x => x.AnswerMessageId,
                    principalTable: "AssistantMessages",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_EscalationRequests_AssistantMessages_QuestionMessageId",
                    column: x => x.QuestionMessageId,
                    principalTable: "AssistantMessages",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_EscalationRequests_Users_AssignedToUserId",
                    column: x => x.AssignedToUserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_EscalationRequests_Users_RequestedByUserId",
                    column: x => x.RequestedByUserId,
                    principalTable: "Users",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_EscalationRequests_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AssistantCitations",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                MessageId = table.Column<Guid>(type: "uuid", nullable: false),
                ChunkId = table.Column<Guid>(type: "uuid", nullable: false),
                Rank = table.Column<int>(type: "integer", nullable: false),
                Score = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AssistantCitations", x => x.Id);
                table.ForeignKey(
                    name: "FK_AssistantCitations_AssistantMessages_MessageId",
                    column: x => x.MessageId,
                    principalTable: "AssistantMessages",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_AssistantCitations_KnowledgeChunks_ChunkId",
                    column: x => x.ChunkId,
                    principalTable: "KnowledgeChunks",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_AssistantCitations_Workspaces_WorkspaceId",
                    column: x => x.WorkspaceId,
                    principalTable: "Workspaces",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AiUsageLogs_UserId",
            table: "AiUsageLogs",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_AiUsageLogs_WorkspaceId_CreatedAt",
            table: "AiUsageLogs",
            columns: new[] { "WorkspaceId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_AssistantCitations_ChunkId",
            table: "AssistantCitations",
            column: "ChunkId");

        migrationBuilder.CreateIndex(
            name: "IX_AssistantCitations_MessageId_Rank",
            table: "AssistantCitations",
            columns: new[] { "MessageId", "Rank" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_AssistantCitations_WorkspaceId",
            table: "AssistantCitations",
            column: "WorkspaceId");

        migrationBuilder.CreateIndex(
            name: "IX_AssistantConversations_UserId",
            table: "AssistantConversations",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_AssistantConversations_WorkspaceId_UserId_CreatedAt",
            table: "AssistantConversations",
            columns: new[] { "WorkspaceId", "UserId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_AssistantMessages_ConversationId_CreatedAt_Id",
            table: "AssistantMessages",
            columns: new[] { "ConversationId", "CreatedAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_AssistantMessages_WorkspaceId",
            table: "AssistantMessages",
            column: "WorkspaceId");

        migrationBuilder.CreateIndex(
            name: "IX_EscalationRequests_AnswerMessageId",
            table: "EscalationRequests",
            column: "AnswerMessageId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_EscalationRequests_AssignedToUserId",
            table: "EscalationRequests",
            column: "AssignedToUserId");

        migrationBuilder.CreateIndex(
            name: "IX_EscalationRequests_ConversationId",
            table: "EscalationRequests",
            column: "ConversationId",
            unique: true,
            filter: "\"Status\" = 'Open'");

        migrationBuilder.CreateIndex(
            name: "IX_EscalationRequests_QuestionMessageId",
            table: "EscalationRequests",
            column: "QuestionMessageId");

        migrationBuilder.CreateIndex(
            name: "IX_EscalationRequests_RequestedByUserId",
            table: "EscalationRequests",
            column: "RequestedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_EscalationRequests_WorkspaceId_Status_CreatedAt",
            table: "EscalationRequests",
            columns: new[] { "WorkspaceId", "Status", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_KnowledgeChunks_DocumentId_ChunkIndex",
            table: "KnowledgeChunks",
            columns: new[] { "DocumentId", "ChunkIndex" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_KnowledgeChunks_SearchText",
            table: "KnowledgeChunks",
            column: "SearchText")
            .Annotation("Npgsql:IndexMethod", "GIN");

        migrationBuilder.CreateIndex(
            name: "IX_KnowledgeChunks_WorkspaceId",
            table: "KnowledgeChunks",
            column: "WorkspaceId");

        migrationBuilder.CreateIndex(
            name: "IX_KnowledgeDocuments_CreatedByUserId",
            table: "KnowledgeDocuments",
            column: "CreatedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_KnowledgeDocuments_MediaAssetId",
            table: "KnowledgeDocuments",
            column: "MediaAssetId");

        migrationBuilder.CreateIndex(
            name: "IX_KnowledgeDocuments_WorkspaceId_Status",
            table: "KnowledgeDocuments",
            columns: new[] { "WorkspaceId", "Status" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AiUsageLogs");

        migrationBuilder.DropTable(
            name: "AssistantCitations");

        migrationBuilder.DropTable(
            name: "EscalationRequests");

        migrationBuilder.DropTable(
            name: "KnowledgeChunks");

        migrationBuilder.DropTable(
            name: "AssistantMessages");

        migrationBuilder.DropTable(
            name: "KnowledgeDocuments");

        migrationBuilder.DropTable(
            name: "AssistantConversations");

        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:PostgresExtension:citext", ",,")
            .OldAnnotation("Npgsql:PostgresExtension:citext", ",,")
            .OldAnnotation("Npgsql:PostgresExtension:vector", ",,");
    }
}
