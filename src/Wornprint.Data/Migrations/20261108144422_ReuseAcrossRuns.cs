using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wornprint.Data.Migrations
{
    /// <inheritdoc />
    public partial class ReuseAcrossRuns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Runs_ShirtId",
                table: "Runs");

            migrationBuilder.AddColumn<string>(
                name: "CompareKey",
                table: "Runs",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReusedComparisons",
                table: "Runs",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ReusedScans",
                table: "Runs",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ScanKey",
                table: "Runs",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ImageScans",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RunId = table.Column<int>(type: "int", nullable: false),
                    SourceImageId = table.Column<int>(type: "int", nullable: false),
                    ContentHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Succeeded = table.Column<bool>(type: "bit", nullable: false),
                    ReusedFromRunId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImageScans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ImageScans_Runs_RunId",
                        column: x => x.RunId,
                        principalTable: "Runs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ImageScans_SourceImages_SourceImageId",
                        column: x => x.SourceImageId,
                        principalTable: "SourceImages",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Runs_ShirtId_ScanKey",
                table: "Runs",
                columns: new[] { "ShirtId", "ScanKey" });

            migrationBuilder.CreateIndex(
                name: "IX_ImageScans_ContentHash",
                table: "ImageScans",
                column: "ContentHash");

            migrationBuilder.CreateIndex(
                name: "IX_ImageScans_RunId_SourceImageId",
                table: "ImageScans",
                columns: new[] { "RunId", "SourceImageId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ImageScans_SourceImageId",
                table: "ImageScans",
                column: "SourceImageId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ImageScans");

            migrationBuilder.DropIndex(
                name: "IX_Runs_ShirtId_ScanKey",
                table: "Runs");

            migrationBuilder.DropColumn(
                name: "CompareKey",
                table: "Runs");

            migrationBuilder.DropColumn(
                name: "ReusedComparisons",
                table: "Runs");

            migrationBuilder.DropColumn(
                name: "ReusedScans",
                table: "Runs");

            migrationBuilder.DropColumn(
                name: "ScanKey",
                table: "Runs");

            migrationBuilder.CreateIndex(
                name: "IX_Runs_ShirtId",
                table: "Runs",
                column: "ShirtId");
        }
    }
}
