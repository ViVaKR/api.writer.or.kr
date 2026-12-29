using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using NpgsqlTypes;
using Pgvector;

#nullable disable

namespace Writer.Migrations.Data.Log;

/// <inheritdoc />
public partial class _20261229154157_InitLog : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "log");

        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:PostgresExtension:btree_gin", ",,")
            .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,")
            .Annotation("Npgsql:PostgresExtension:pgcrypto", ",,")
            .Annotation("Npgsql:PostgresExtension:postgis", ",,")
            .Annotation("Npgsql:PostgresExtension:vector", ",,");

        migrationBuilder.CreateTable(
            name: "audit_logs",
            schema: "log",
            columns: table => new
            {
                id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                category = table.Column<string>(type: "text", maxLength: 100, nullable: true),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                user_email = table.Column<string>(type: "varchar(256)", maxLength: 256, nullable: false),
                action_type = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                request_path = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                http_method = table.Column<string>(type: "text", nullable: true),
                ip_address = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: true),
                user_agent = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                is_success = table.Column<bool>(type: "boolean", nullable: false),
                message = table.Column<string>(type: "text", nullable: true),
                old_value = table.Column<string>(type: "jsonb", nullable: true),
                new_value = table.Column<string>(type: "jsonb", nullable: true),
                created_at = table.Column<DateTime>(type: "timestamptz", nullable: false, defaultValueSql: "NOW()"),
                embedding = table.Column<Vector>(type: "vector(1024)", nullable: true),
                search_vector = table.Column<NpgsqlTsVector>(type: "tsvector", nullable: true, computedColumnSql: "setweight(to_tsvector('simple', coalesce(\"category\", '')), 'A') || setweight(to_tsvector('simple', coalesce(\"action_type\", '')), 'B') || setweight(to_tsvector('simple', coalesce(\"ip_address\", '')), 'B') || setweight(to_tsvector('simple', coalesce(\"user_email\", '')), 'C') || setweight(jsonb_to_tsvector('simple', coalesce(\"new_value\", '{}'::jsonb), '[\"string\"]'), 'C') || setweight(to_tsvector('simple', coalesce(\"http_method\", '')), 'D')", stored: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_audit_logs", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_audit_logs_action_type",
            schema: "log",
            table: "audit_logs",
            column: "action_type");

        migrationBuilder.CreateIndex(
            name: "ix_audit_logs_created_at",
            schema: "log",
            table: "audit_logs",
            column: "created_at");

        migrationBuilder.CreateIndex(
            name: "ix_audit_logs_embedding",
            schema: "log",
            table: "audit_logs",
            column: "embedding")
            .Annotation("Npgsql:IndexMethod", "hnsw")
            .Annotation("Npgsql:IndexOperators", new[] { "vector_cosine_ops" });

        migrationBuilder.CreateIndex(
            name: "ix_audit_logs_is_success",
            schema: "log",
            table: "audit_logs",
            column: "is_success",
            filter: "is_success = false");

        migrationBuilder.CreateIndex(
            name: "ix_audit_logs_search_vector",
            schema: "log",
            table: "audit_logs",
            column: "search_vector")
            .Annotation("Npgsql:IndexMethod", "GIN");

        migrationBuilder.CreateIndex(
            name: "ix_audit_logs_user_id",
            schema: "log",
            table: "audit_logs",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "ix_audit_logs_vector_date",
            schema: "log",
            table: "audit_logs",
            columns: new[] { "search_vector", "created_at" })
            .Annotation("Npgsql:IndexMethod", "GIN");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "audit_logs",
            schema: "log");

        migrationBuilder.AlterDatabase()
            .OldAnnotation("Npgsql:PostgresExtension:btree_gin", ",,")
            .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,")
            .OldAnnotation("Npgsql:PostgresExtension:pgcrypto", ",,")
            .OldAnnotation("Npgsql:PostgresExtension:postgis", ",,")
            .OldAnnotation("Npgsql:PostgresExtension:vector", ",,");
    }
}
