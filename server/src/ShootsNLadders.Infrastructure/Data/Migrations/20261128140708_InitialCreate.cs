using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShootsNLadders.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261128140708_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Entries",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Date = table.Column<DateOnly>(type: "TEXT", nullable: false),
                Physical = table.Column<int>(type: "INTEGER", nullable: false),
                Mental = table.Column<int>(type: "INTEGER", nullable: false),
                Emotional = table.Column<int>(type: "INTEGER", nullable: false),
                Note = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Entries", x => x.Id);
                table.CheckConstraint("CK_Entries_Ratings", "Physical BETWEEN 1 AND 10 AND Mental BETWEEN 1 AND 10 AND Emotional BETWEEN 1 AND 10");
            });

        migrationBuilder.CreateIndex(
            name: "IX_Entries_Date",
            table: "Entries",
            column: "Date",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Entries");
    }
}
