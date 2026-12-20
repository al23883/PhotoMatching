using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Veriworn.Data.Migrations
{
    /// <inheritdoc />
    public partial class ReportAuditLog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ReportAuditLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IssuedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ShirtId = table.Column<int>(type: "int", nullable: false),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    Reference = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Issue = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    UserEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    SignerName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReportAuditLogs", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ReportAuditLogs_CompanyId_IssuedUtc",
                table: "ReportAuditLogs",
                columns: new[] { "CompanyId", "IssuedUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ReportAuditLogs_ShirtId",
                table: "ReportAuditLogs",
                column: "ShirtId");

            // Reports issued before the log existed, from the history kept with each report.
            migrationBuilder.Sql("""
                INSERT INTO ReportAuditLogs (IssuedUtc, ShirtId, CompanyId, Reference, Issue, UserId, UserEmail, SignerName)
                SELECT i.IssuedUtc, r.ShirtId, r.CompanyId, r.Reference, i.Issue, i.IssuedById, u.Email, i.SignerName
                FROM ShirtReportIssues i JOIN ShirtReports r ON r.Id = i.ShirtReportId LEFT JOIN AspNetUsers u ON u.Id = i.IssuedById
                ORDER BY i.IssuedUtc;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReportAuditLogs");
        }
    }
}
