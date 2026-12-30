using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Writer.Migrations.Data.Public;

/// <inheritdoc />
public partial class _20261230215937_AddBaduk : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "baduk_games",
            schema: "public",
            columns: table => new
            {
                id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                my_color = table.Column<string>(type: "text", nullable: false),
                opponent_level = table.Column<string>(type: "text", nullable: false),
                komi = table.Column<decimal>(type: "numeric(4,1)", precision: 4, scale: 1, nullable: false),
                sgf = table.Column<string>(type: "text", nullable: false),
                move_count = table.Column<int>(type: "integer", nullable: false),
                status = table.Column<string>(type: "text", nullable: false),
                result = table.Column<string>(type: "text", nullable: true),
                created_at = table.Column<DateTime>(type: "timestamptz", nullable: false, defaultValueSql: "NOW()"),
                updated_at = table.Column<DateTime>(type: "timestamptz", nullable: false, defaultValueSql: "NOW()")
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_baduk_games", x => x.id);
                table.CheckConstraint("ck_baduk_games_my_color", "my_color IN ('B', 'W')");
                table.CheckConstraint("ck_baduk_games_status", "status IN ('playing', 'finished')");
            });

        migrationBuilder.CreateTable(
            name: "baduk_profiles",
            schema: "public",
            columns: table => new
            {
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                declared_rank = table.Column<string>(type: "text", nullable: true),
                preferred_level = table.Column<string>(type: "text", nullable: true),
                preferred_color = table.Column<string>(type: "text", nullable: true),
                updated_at = table.Column<DateTime>(type: "timestamptz", nullable: false, defaultValueSql: "NOW()")
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_baduk_profiles", x => x.user_id);
                table.CheckConstraint("ck_baduk_profiles_declared_rank", "declared_rank ~ '^(([1-9]|1[0-8])k|[1-9]d)$'");
                table.CheckConstraint("ck_baduk_profiles_preferred_color", "preferred_color IN ('B', 'W')");
                table.CheckConstraint("ck_baduk_profiles_preferred_level", "preferred_level ~ '^(([1-9]|1[0-9]|20)k|[1-9]d)$'");
            });

        migrationBuilder.CreateIndex(
            name: "ix_baduk_games_user_id_created_at",
            schema: "public",
            table: "baduk_games",
            columns: new[] { "user_id", "created_at" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "baduk_games",
            schema: "public");

        migrationBuilder.DropTable(
            name: "baduk_profiles",
            schema: "public");
    }
}
