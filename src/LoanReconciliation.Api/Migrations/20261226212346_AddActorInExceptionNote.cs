using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LoanReconciliation.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddActorInExceptionNote : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Actor",
                table: "ExceptionNotes",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "ExceptionNotes",
                keyColumn: "Id",
                keyValue: 1,
                column: "Actor",
                value: "system");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Actor",
                table: "ExceptionNotes");
        }
    }
}
