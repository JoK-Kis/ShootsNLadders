using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShootsNLadders.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261129191905_EncryptEntryFields : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_Entries_Ratings",
            table: "Entries");

        migrationBuilder.AlterColumn<byte[]>(
            name: "Physical",
            table: "Entries",
            type: "BLOB",
            nullable: false,
            oldClrType: typeof(int),
            oldType: "INTEGER");

        migrationBuilder.AlterColumn<byte[]>(
            name: "Note",
            table: "Entries",
            type: "BLOB",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "TEXT",
            oldMaxLength: 500,
            oldNullable: true);

        migrationBuilder.AlterColumn<byte[]>(
            name: "Mental",
            table: "Entries",
            type: "BLOB",
            nullable: false,
            oldClrType: typeof(int),
            oldType: "INTEGER");

        migrationBuilder.AlterColumn<byte[]>(
            name: "Emotional",
            table: "Entries",
            type: "BLOB",
            nullable: false,
            oldClrType: typeof(int),
            oldType: "INTEGER");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<int>(
            name: "Physical",
            table: "Entries",
            type: "INTEGER",
            nullable: false,
            oldClrType: typeof(byte[]),
            oldType: "BLOB");

        migrationBuilder.AlterColumn<string>(
            name: "Note",
            table: "Entries",
            type: "TEXT",
            maxLength: 500,
            nullable: true,
            oldClrType: typeof(byte[]),
            oldType: "BLOB",
            oldNullable: true);

        migrationBuilder.AlterColumn<int>(
            name: "Mental",
            table: "Entries",
            type: "INTEGER",
            nullable: false,
            oldClrType: typeof(byte[]),
            oldType: "BLOB");

        migrationBuilder.AlterColumn<int>(
            name: "Emotional",
            table: "Entries",
            type: "INTEGER",
            nullable: false,
            oldClrType: typeof(byte[]),
            oldType: "BLOB");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Entries_Ratings",
            table: "Entries",
            sql: "Physical BETWEEN 1 AND 10 AND Mental BETWEEN 1 AND 10 AND Emotional BETWEEN 1 AND 10");
    }
}
