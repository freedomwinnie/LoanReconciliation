using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace LoanReconciliation.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Exceptions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LoanId = table.Column<int>(type: "int", nullable: false),
                    CalculatedBalanceCents = table.Column<long>(type: "bigint", nullable: false),
                    ReportedBalanceCents = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Exceptions", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "Exceptions",
                columns: new[] { "Id", "CalculatedBalanceCents", "CreatedAtUtc", "LoanId", "ReportedBalanceCents", "Status" },
                values: new object[,]
                {
                    { 1, 1191980L, new DateTime(2026, 12, 15, 9, 0, 0, 0, DateTimeKind.Utc), 101, 1196000L, "Open" },
                    { 2, 1197000L, new DateTime(2026, 12, 15, 9, 0, 1, 0, DateTimeKind.Utc), 102, 1196000L, "Open" },
                    { 3, 1181980L, new DateTime(2026, 12, 15, 9, 0, 2, 0, DateTimeKind.Utc), 103, 1191980L, "Resolved" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Exceptions");
        }
    }
}
