using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wornprint.Data.Migrations
{
    /// <inheritdoc />
    public partial class ReportIssuesAndQuickOpinion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Kind",
                table: "ShirtReports",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "SignatureResult",
                table: "ShirtReports",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ShirtReportIssues",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ShirtReportId = table.Column<int>(type: "int", nullable: false),
                    Issue = table.Column<int>(type: "int", nullable: false),
                    IssuedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    Grade = table.Column<int>(type: "int", nullable: true),
                    SignatureResult = table.Column<int>(type: "int", nullable: true),
                    Headline = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SnapshotJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IssuedById = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    SignerName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SignerRole = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ReviewNote = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ImagesAnalysed = table.Column<int>(type: "int", nullable: false),
                    ImagesLicensed = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShirtReportIssues", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ShirtReportIssues_ShirtReports_ShirtReportId",
                        column: x => x.ShirtReportId,
                        principalTable: "ShirtReports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ShirtReportIssues_ShirtReportId_Issue",
                table: "ShirtReportIssues",
                columns: new[] { "ShirtReportId", "Issue" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ShirtReportIssues");

            migrationBuilder.DropColumn(
                name: "Kind",
                table: "ShirtReports");

            migrationBuilder.DropColumn(
                name: "SignatureResult",
                table: "ShirtReports");
        }
    }
}
