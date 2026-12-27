using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LoanReconciliation.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddUpdatedAtUtcInExceptionNote : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAtUtc",
                table: "ExceptionNotes",
                type: "datetime2",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "ExceptionNotes",
                keyColumn: "Id",
                keyValue: 1,
                column: "UpdatedAtUtc",
                value: null);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UpdatedAtUtc",
                table: "ExceptionNotes");
        }
    }
}
