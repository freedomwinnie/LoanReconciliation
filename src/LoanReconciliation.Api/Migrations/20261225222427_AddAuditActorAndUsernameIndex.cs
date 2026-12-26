using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LoanReconciliation.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddAuditActorAndUsernameIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Actor",
                table: "AuditRecords",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "AuditRecords",
                keyColumn: "Id",
                keyValue: 1,
                column: "Actor",
                value: "system");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Username",
                table: "Users",
                column: "Username",
                unique: true,
                filter: "[Username] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Users_Username",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "Actor",
                table: "AuditRecords");
        }
    }
}
