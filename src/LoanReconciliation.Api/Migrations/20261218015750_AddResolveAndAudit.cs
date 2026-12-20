using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LoanReconciliation.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddResolveAndAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ResolutionNote",
                table: "Exceptions",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ResolvedAtUtc",
                table: "Exceptions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AuditRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExceptionId = table.Column<int>(type: "int", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuditRecords_Exceptions_ExceptionId",
                        column: x => x.ExceptionId,
                        principalTable: "Exceptions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "AuditRecords",
                columns: new[] { "Id", "Action", "CreatedAtUtc", "ExceptionId", "Note" },
                values: new object[] { 1, "Resolved", new DateTime(2026, 12, 15, 10, 0, 0, 0, DateTimeKind.Utc), 3, "Reported balance included a pending payment; Verified and closed." });

            migrationBuilder.UpdateData(
                table: "Exceptions",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "ResolutionNote", "ResolvedAtUtc" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "Exceptions",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "ResolutionNote", "ResolvedAtUtc" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "Exceptions",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "ResolutionNote", "ResolvedAtUtc" },
                values: new object[] { "Reported balance included a pending payment; Verified and closed.", new DateTime(2026, 12, 15, 10, 0, 0, 0, DateTimeKind.Utc) });

            migrationBuilder.CreateIndex(
                name: "IX_AuditRecords_ExceptionId",
                table: "AuditRecords",
                column: "ExceptionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuditRecords");

            migrationBuilder.DropColumn(
                name: "ResolutionNote",
                table: "Exceptions");

            migrationBuilder.DropColumn(
                name: "ResolvedAtUtc",
                table: "Exceptions");
        }
    }
}
