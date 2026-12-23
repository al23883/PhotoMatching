using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Veriworn.Data.Migrations
{
    /// <inheritdoc />
    public partial class ShirtCustomer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CustomerAddress",
                table: "Shirts",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CustomerEmail",
                table: "Shirts",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CustomerFirstName",
                table: "Shirts",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CustomerPhone",
                table: "Shirts",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CustomerSurname",
                table: "Shirts",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CustomerAddress",
                table: "Shirts");

            migrationBuilder.DropColumn(
                name: "CustomerEmail",
                table: "Shirts");

            migrationBuilder.DropColumn(
                name: "CustomerFirstName",
                table: "Shirts");

            migrationBuilder.DropColumn(
                name: "CustomerPhone",
                table: "Shirts");

            migrationBuilder.DropColumn(
                name: "CustomerSurname",
                table: "Shirts");
        }
    }
}
