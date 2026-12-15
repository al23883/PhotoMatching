using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wornprint.Data.Migrations
{
    /// <summary>The CSV import is replaced by the spider: drops SizeImports, adds ScrapeRuns and ScrapePages (its checkpoint), and Stage/Season on size records.</summary>
    public partial class SizeSpider : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PlayerShirtSizes_SizeImports_ImportId",
                table: "PlayerShirtSizes");

            migrationBuilder.DropTable(
                name: "SizeImports");

            migrationBuilder.RenameColumn(
                name: "ImportId",
                table: "PlayerShirtSizes",
                newName: "RunId");

            migrationBuilder.RenameIndex(
                name: "IX_PlayerShirtSizes_ImportId",
                table: "PlayerShirtSizes",
                newName: "IX_PlayerShirtSizes_RunId");

            // The old ids pointed at CSV imports, which are gone; the spider fills this in when it next reads each page.
            migrationBuilder.Sql("UPDATE PlayerShirtSizes SET RunId = NULL");

            migrationBuilder.AddColumn<string>(
                name: "Season",
                table: "PlayerShirtSizes",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Stage",
                table: "PlayerShirtSizes",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ScrapePages",
                columns: table => new
                {
                    PageId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SourceId = table.Column<int>(type: "int", nullable: false),
                    Url = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    LastModified = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Attempts = table.Column<int>(type: "int", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DiscoveredUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FetchedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FetchedLastModified = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScrapePages", x => x.PageId);
                    table.ForeignKey(
                        name: "FK_ScrapePages_DataSources_SourceId",
                        column: x => x.SourceId,
                        principalTable: "DataSources",
                        principalColumn: "SourceId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ScrapeRuns",
                columns: table => new
                {
                    RunId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FromScratch = table.Column<bool>(type: "bit", nullable: false),
                    StartedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    StartedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    HeartbeatUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FinishedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PagesTotal = table.Column<int>(type: "int", nullable: false),
                    PagesFinished = table.Column<int>(type: "int", nullable: false),
                    PagesFetched = table.Column<int>(type: "int", nullable: false),
                    PagesSkipped = table.Column<int>(type: "int", nullable: false),
                    PagesFailed = table.Column<int>(type: "int", nullable: false),
                    RecordsAdded = table.Column<int>(type: "int", nullable: false),
                    RecordsUpdated = table.Column<int>(type: "int", nullable: false),
                    RecordsUnchanged = table.Column<int>(type: "int", nullable: false),
                    LastError = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    StopReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Log = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScrapeRuns", x => x.RunId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ScrapePages_SourceId_Status",
                table: "ScrapePages",
                columns: new[] { "SourceId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ScrapePages_SourceId_Url",
                table: "ScrapePages",
                columns: new[] { "SourceId", "Url" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScrapeRuns_StartedUtc",
                table: "ScrapeRuns",
                column: "StartedUtc");

            migrationBuilder.AddForeignKey(
                name: "FK_PlayerShirtSizes_ScrapeRuns_RunId",
                table: "PlayerShirtSizes",
                column: "RunId",
                principalTable: "ScrapeRuns",
                principalColumn: "RunId",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PlayerShirtSizes_ScrapeRuns_RunId",
                table: "PlayerShirtSizes");

            migrationBuilder.DropTable(
                name: "ScrapePages");

            migrationBuilder.DropTable(
                name: "ScrapeRuns");

            migrationBuilder.DropColumn(
                name: "Season",
                table: "PlayerShirtSizes");

            migrationBuilder.DropColumn(
                name: "Stage",
                table: "PlayerShirtSizes");

            migrationBuilder.RenameColumn(
                name: "RunId",
                table: "PlayerShirtSizes",
                newName: "ImportId");

            migrationBuilder.RenameIndex(
                name: "IX_PlayerShirtSizes_RunId",
                table: "PlayerShirtSizes",
                newName: "IX_PlayerShirtSizes_ImportId");

            migrationBuilder.CreateTable(
                name: "SizeImports",
                columns: table => new
                {
                    ImportId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DryRun = table.Column<bool>(type: "bit", nullable: false),
                    Error = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    FileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    FinishedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ImportedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Log = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RowsAdded = table.Column<int>(type: "int", nullable: false),
                    RowsRead = table.Column<int>(type: "int", nullable: false),
                    RowsSkipped = table.Column<int>(type: "int", nullable: false),
                    RowsUnchanged = table.Column<int>(type: "int", nullable: false),
                    RowsUpdated = table.Column<int>(type: "int", nullable: false),
                    StartedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SizeImports", x => x.ImportId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SizeImports_StartedUtc",
                table: "SizeImports",
                column: "StartedUtc");

            migrationBuilder.AddForeignKey(
                name: "FK_PlayerShirtSizes_SizeImports_ImportId",
                table: "PlayerShirtSizes",
                column: "ImportId",
                principalTable: "SizeImports",
                principalColumn: "ImportId",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
