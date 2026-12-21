using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LoanReconciliation.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddReopen : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ReopenedAtUtc",
                table: "Exceptions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReopenedNote",
                table: "Exceptions",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Exceptions",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "ReopenedAtUtc", "ReopenedNote" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "Exceptions",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "ReopenedAtUtc", "ReopenedNote" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "Exceptions",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "ReopenedAtUtc", "ReopenedNote" },
                values: new object[] { null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReopenedAtUtc",
                table: "Exceptions");

            migrationBuilder.DropColumn(
                name: "ReopenedNote",
                table: "Exceptions");
        }
    }
}
