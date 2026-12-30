using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Writer.Migrations.Data.Auth;

/// <inheritdoc />
public partial class _20261230215859_IdentityProfile : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<string>(
            name: "full_name",
            schema: "auth",
            table: "users",
            type: "text",
            maxLength: 256,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "text",
            oldMaxLength: 256);

        migrationBuilder.AddColumn<DateTime>(
            name: "privacy_agreed_at",
            schema: "auth",
            table: "users",
            type: "timestamptz",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "terms_agreed_at",
            schema: "auth",
            table: "users",
            type: "timestamptz",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "privacy_agreed_at",
            schema: "auth",
            table: "users");

        migrationBuilder.DropColumn(
            name: "terms_agreed_at",
            schema: "auth",
            table: "users");

        migrationBuilder.AlterColumn<string>(
            name: "full_name",
            schema: "auth",
            table: "users",
            type: "text",
            maxLength: 256,
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "text",
            oldMaxLength: 256,
            oldNullable: true);
    }
}
