using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wornprint.Data.Migrations
{
    /// <inheritdoc />
    public partial class FeatureBoxes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Archived",
                table: "ShirtFeatures",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "RefBox",
                table: "ShirtFeatures",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RefImageId",
                table: "ShirtFeatures",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MatchBox",
                table: "FeatureFindings",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Archived",
                table: "ShirtFeatures");

            migrationBuilder.DropColumn(
                name: "RefBox",
                table: "ShirtFeatures");

            migrationBuilder.DropColumn(
                name: "RefImageId",
                table: "ShirtFeatures");

            migrationBuilder.DropColumn(
                name: "MatchBox",
                table: "FeatureFindings");
        }
    }
}
