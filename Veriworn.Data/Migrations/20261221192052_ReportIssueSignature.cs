using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Veriworn.Data.Migrations
{
    /// <inheritdoc />
    public partial class ReportIssueSignature : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SignatureFileId",
                table: "ShirtReportIssues",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ShirtReportIssues_SignatureFileId",
                table: "ShirtReportIssues",
                column: "SignatureFileId");

            migrationBuilder.AddForeignKey(
                name: "FK_ShirtReportIssues_StoredFiles_SignatureFileId",
                table: "ShirtReportIssues",
                column: "SignatureFileId",
                principalTable: "StoredFiles",
                principalColumn: "Id");

            // The latest version of each report still has its signature. The ones before it were deleted when it was re-issued.
            migrationBuilder.Sql("""
                UPDATE i SET SignatureFileId = r.SignatureFileId
                FROM ShirtReportIssues i JOIN ShirtReports r ON r.Id = i.ShirtReportId AND r.Issue = i.Issue;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ShirtReportIssues_StoredFiles_SignatureFileId",
                table: "ShirtReportIssues");

            migrationBuilder.DropIndex(
                name: "IX_ShirtReportIssues_SignatureFileId",
                table: "ShirtReportIssues");

            migrationBuilder.DropColumn(
                name: "SignatureFileId",
                table: "ShirtReportIssues");
        }
    }
}
