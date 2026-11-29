using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShootsNLadders.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261129184940_AddEntryUserId : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Entries_Date",
            table: "Entries");

        migrationBuilder.AddColumn<Guid>(
            name: "UserId",
            table: "Entries",
            type: "TEXT",
            nullable: false,
            defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

        migrationBuilder.CreateIndex(
            name: "IX_Entries_UserId_Date",
            table: "Entries",
            columns: new[] { "UserId", "Date" },
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "FK_Entries_AspNetUsers_UserId",
            table: "Entries",
            column: "UserId",
            principalTable: "AspNetUsers",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Entries_AspNetUsers_UserId",
            table: "Entries");

        migrationBuilder.DropIndex(
            name: "IX_Entries_UserId_Date",
            table: "Entries");

        migrationBuilder.DropColumn(
            name: "UserId",
            table: "Entries");

        migrationBuilder.CreateIndex(
            name: "IX_Entries_Date",
            table: "Entries",
            column: "Date",
            unique: true);
    }
}
