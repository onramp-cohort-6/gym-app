using Microsoft.EntityFrameworkCore.Migrations;
using Pgvector;

#nullable disable

namespace Core.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261228092140_SizeKnowledgeEmbeddings : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<Vector>(
            name: "Embedding",
            table: "KnowledgeChunks",
            type: "vector(1024)",
            nullable: false,
            oldClrType: typeof(Vector),
            oldType: "vector");

        migrationBuilder.CreateIndex(
            name: "IX_KnowledgeChunks_Embedding",
            table: "KnowledgeChunks",
            column: "Embedding")
            .Annotation("Npgsql:IndexMethod", "hnsw")
            .Annotation("Npgsql:IndexOperators", new[] { "vector_cosine_ops" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_KnowledgeChunks_Embedding",
            table: "KnowledgeChunks");

        migrationBuilder.AlterColumn<Vector>(
            name: "Embedding",
            table: "KnowledgeChunks",
            type: "vector",
            nullable: false,
            oldClrType: typeof(Vector),
            oldType: "vector(1024)");
    }
}
