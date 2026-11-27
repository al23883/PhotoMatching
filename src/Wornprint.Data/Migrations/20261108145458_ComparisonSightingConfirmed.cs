using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wornprint.Data.Migrations
{
    /// <inheritdoc />
    public partial class ComparisonSightingConfirmed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "SightingConfirmed",
                table: "Comparisons",
                type: "bit",
                nullable: false,
                defaultValue: true);

            // Existing comparisons: the scorer wrote this sentence whenever the sighting wasn't confirmed.
            migrationBuilder.Sql(
                "UPDATE Comparisons SET SightingConfirmed = 0 WHERE ScoringExplanation LIKE '%could not confirm the target player%'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SightingConfirmed",
                table: "Comparisons");
        }
    }
}
