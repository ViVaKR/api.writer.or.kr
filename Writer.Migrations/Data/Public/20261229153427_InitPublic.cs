using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Writer.Migrations.Data.Public;

/// <inheritdoc />
public partial class _20261229153427_InitPublic : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "public");

        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:PostgresExtension:btree_gin", ",,")
            .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,")
            .Annotation("Npgsql:PostgresExtension:pgcrypto", ",,")
            .Annotation("Npgsql:PostgresExtension:postgis", ",,")
            .Annotation("Npgsql:PostgresExtension:vector", ",,");

        migrationBuilder.CreateTable(
            name: "file_datas",
            schema: "public",
            columns: table => new
            {
                id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                stored_file_name = table.Column<string>(type: "text", nullable: false),
                path = table.Column<string>(type: "text", nullable: false),
                thumbnail_path = table.Column<string>(type: "text", nullable: true),
                webp_path = table.Column<string>(type: "text", nullable: true),
                size = table.Column<long>(type: "bigint", nullable: true),
                original_filename = table.Column<string>(type: "text", nullable: false),
                content_type = table.Column<string>(type: "text", nullable: false),
                is_shared = table.Column<bool>(type: "boolean", nullable: true, defaultValue: false),
                file_type = table.Column<int>(type: "integer", nullable: false),
                status = table.Column<int>(type: "integer", nullable: false),
                deleted_at = table.Column<DateTime>(type: "timestamptz", nullable: true),
                created_at = table.Column<DateTime>(type: "timestamptz", nullable: false),
                updated_at = table.Column<DateTime>(type: "timestamptz", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_file_datas", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_file_datas_created_at",
            schema: "public",
            table: "file_datas",
            column: "created_at");

        migrationBuilder.CreateIndex(
            name: "ix_file_datas_original_filename",
            schema: "public",
            table: "file_datas",
            column: "original_filename");

        migrationBuilder.CreateIndex(
            name: "ix_file_datas_stored_file_name",
            schema: "public",
            table: "file_datas",
            column: "stored_file_name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_file_datas_user_id_created_at",
            schema: "public",
            table: "file_datas",
            columns: new[] { "user_id", "created_at" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "file_datas",
            schema: "public");

        migrationBuilder.AlterDatabase()
            .OldAnnotation("Npgsql:PostgresExtension:btree_gin", ",,")
            .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,")
            .OldAnnotation("Npgsql:PostgresExtension:pgcrypto", ",,")
            .OldAnnotation("Npgsql:PostgresExtension:postgis", ",,")
            .OldAnnotation("Npgsql:PostgresExtension:vector", ",,");
    }
}
