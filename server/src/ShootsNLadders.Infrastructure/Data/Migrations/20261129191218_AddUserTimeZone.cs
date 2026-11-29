using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShootsNLadders.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261129191218_AddUserTimeZone : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "TimeZoneId",
            table: "AspNetUsers",
            type: "TEXT",
            maxLength: 100,
            nullable: false,
            defaultValue: "UTC");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "TimeZoneId",
            table: "AspNetUsers");
    }
}
