using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wornprint.Data.Migrations
{
    /// <inheritdoc />
    public partial class EconomyMode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Prescreen",
                table: "Sightings",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PrescreenReason",
                table: "Sightings",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CostUsd",
                table: "Runs",
                type: "decimal(12,4)",
                precision: 12,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "Economy",
                table: "Runs",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "PrescreenedOut",
                table: "Runs",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Prescreen",
                table: "FeatureFindings",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PrescreenReason",
                table: "FeatureFindings",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Prescreen",
                table: "Sightings");

            migrationBuilder.DropColumn(
                name: "PrescreenReason",
                table: "Sightings");

            migrationBuilder.DropColumn(
                name: "CostUsd",
                table: "Runs");

            migrationBuilder.DropColumn(
                name: "Economy",
                table: "Runs");

            migrationBuilder.DropColumn(
                name: "PrescreenedOut",
                table: "Runs");

            migrationBuilder.DropColumn(
                name: "Prescreen",
                table: "FeatureFindings");

            migrationBuilder.DropColumn(
                name: "PrescreenReason",
                table: "FeatureFindings");
        }
    }
}
