using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LoanReconciliation.Api.Migrations
{
    /// <inheritdoc />
    public partial class ModifyExceptionNote : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "UpdatedAtUtc",
                table: "ExceptionNotes",
                newName: "LastModifiedAtUtc");

            migrationBuilder.RenameColumn(
                name: "Actor",
                table: "ExceptionNotes",
                newName: "LastModifiedBy");

            migrationBuilder.AddColumn<string>(
                name: "Author",
                table: "ExceptionNotes",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "ExceptionNotes",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Author", "LastModifiedBy" },
                values: new object[] { "system", null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Author",
                table: "ExceptionNotes");

            migrationBuilder.RenameColumn(
                name: "LastModifiedBy",
                table: "ExceptionNotes",
                newName: "Actor");

            migrationBuilder.RenameColumn(
                name: "LastModifiedAtUtc",
                table: "ExceptionNotes",
                newName: "UpdatedAtUtc");

            migrationBuilder.UpdateData(
                table: "ExceptionNotes",
                keyColumn: "Id",
                keyValue: 1,
                column: "Actor",
                value: "system");
        }
    }
}
