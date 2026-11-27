using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wornprint.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCompanies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CompanyId",
                table: "Shirts",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "CompanyId",
                table: "Runs",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "CompanyId",
                table: "Libraries",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "CurrentCompanyId",
                table: "AspNetUsers",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Companies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    LegalName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Tagline = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RegistrationNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Website = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PrimaryColor = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: true),
                    SecondaryColor = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: true),
                    LogoImage = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    LogoContentType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    LogoUpdatedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReportTemplateJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CertificateTemplateJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Companies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CompanyMembers",
                columns: table => new
                {
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Role = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    JoinedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanyMembers", x => new { x.CompanyId, x.UserId });
                    table.ForeignKey(
                        name: "FK_CompanyMembers_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CompanyMembers_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // ---- Move existing data into companies (before the old user columns are dropped) ----
            // Every existing user gets a company of their own, named after their business name (or their name),
            // taking their logo and their "show logo" settings. Their shirts, libraries and reports move into it.
            migrationBuilder.Sql(@"
DECLARE @map TABLE (UserId nvarchar(450) NOT NULL, CompanyId int NOT NULL);

MERGE INTO Companies AS t
USING (
    SELECT Id,
           LEFT(COALESCE(NULLIF(LTRIM(RTRIM(Organisation)), ''), NULLIF(LTRIM(RTRIM(DisplayName)), ''), Email, UserName, 'My Company'), 200) AS Name,
           LogoImage, LogoContentType, LogoUpdatedUtc,
           CONCAT('{""showLogo"":', CASE WHEN LogoOnReport = 1 THEN 'true' ELSE 'false' END, '}') AS ReportTemplateJson,
           CONCAT('{""showLogo"":', CASE WHEN LogoOnCertificate = 1 THEN 'true' ELSE 'false' END, '}') AS CertificateTemplateJson
    FROM AspNetUsers
) AS s ON 1 = 0
WHEN NOT MATCHED THEN
    INSERT (Name, LogoImage, LogoContentType, LogoUpdatedUtc, ReportTemplateJson, CertificateTemplateJson, CreatedUtc)
    VALUES (s.Name, s.LogoImage, s.LogoContentType, s.LogoUpdatedUtc, s.ReportTemplateJson, s.CertificateTemplateJson, SYSUTCDATETIME())
OUTPUT s.Id, inserted.Id INTO @map (UserId, CompanyId);

INSERT INTO CompanyMembers (CompanyId, UserId, Role, JoinedUtc)
SELECT CompanyId, UserId, 'Owner', SYSUTCDATETIME() FROM @map;

UPDATE u SET CurrentCompanyId = m.CompanyId FROM AspNetUsers u JOIN @map m ON m.UserId = u.Id;
UPDATE x SET CompanyId = m.CompanyId FROM Shirts x JOIN @map m ON m.UserId = x.OwnerId;
UPDATE x SET CompanyId = m.CompanyId FROM Libraries x JOIN @map m ON m.UserId = x.OwnerId;
-- A report always belongs to its shirt's company.
UPDATE r SET CompanyId = s.CompanyId FROM Runs r JOIN Shirts s ON s.Id = r.ShirtId WHERE s.CompanyId <> 0;

-- Anything with no (or an unknown) owner goes into one shared company, owned by the site admins.
IF EXISTS (SELECT 1 FROM Shirts WHERE CompanyId = 0) OR EXISTS (SELECT 1 FROM Libraries WHERE CompanyId = 0) OR EXISTS (SELECT 1 FROM Runs WHERE CompanyId = 0)
BEGIN
    INSERT INTO Companies (Name, CreatedUtc) VALUES ('Shared Company', SYSUTCDATETIME());
    DECLARE @shared int = SCOPE_IDENTITY();
    UPDATE Shirts SET CompanyId = @shared WHERE CompanyId = 0;
    UPDATE Libraries SET CompanyId = @shared WHERE CompanyId = 0;
    UPDATE r SET CompanyId = s.CompanyId FROM Runs r JOIN Shirts s ON s.Id = r.ShirtId WHERE r.CompanyId = 0;
    UPDATE Runs SET CompanyId = @shared WHERE CompanyId = 0;
    INSERT INTO CompanyMembers (CompanyId, UserId, Role, JoinedUtc)
    SELECT DISTINCT @shared, ur.UserId, 'Owner', SYSUTCDATETIME()
    FROM AspNetUserRoles ur JOIN AspNetRoles ro ON ro.Id = ur.RoleId WHERE ro.Name = 'Admin';
END
");

            migrationBuilder.CreateIndex(
                name: "IX_Shirts_CompanyId",
                table: "Shirts",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_Runs_CompanyId",
                table: "Runs",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_Libraries_CompanyId",
                table: "Libraries",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyMembers_UserId",
                table: "CompanyMembers",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Libraries_Companies_CompanyId",
                table: "Libraries",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Runs_Companies_CompanyId",
                table: "Runs",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Shirts_Companies_CompanyId",
                table: "Shirts",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // The logo and organisation now live on the company.
            migrationBuilder.DropColumn(
                name: "LogoContentType",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "LogoImage",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "LogoOnCertificate",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "LogoOnReport",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "LogoUpdatedUtc",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "Organisation",
                table: "AspNetUsers");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Libraries_Companies_CompanyId",
                table: "Libraries");

            migrationBuilder.DropForeignKey(
                name: "FK_Runs_Companies_CompanyId",
                table: "Runs");

            migrationBuilder.DropForeignKey(
                name: "FK_Shirts_Companies_CompanyId",
                table: "Shirts");

            migrationBuilder.DropTable(
                name: "CompanyMembers");

            migrationBuilder.DropTable(
                name: "Companies");

            migrationBuilder.DropIndex(
                name: "IX_Shirts_CompanyId",
                table: "Shirts");

            migrationBuilder.DropIndex(
                name: "IX_Runs_CompanyId",
                table: "Runs");

            migrationBuilder.DropIndex(
                name: "IX_Libraries_CompanyId",
                table: "Libraries");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "Shirts");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "Runs");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "Libraries");

            migrationBuilder.DropColumn(
                name: "CurrentCompanyId",
                table: "AspNetUsers");

            migrationBuilder.AddColumn<string>(
                name: "LogoContentType",
                table: "AspNetUsers",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "LogoImage",
                table: "AspNetUsers",
                type: "varbinary(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "LogoOnCertificate",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "LogoOnReport",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "LogoUpdatedUtc",
                table: "AspNetUsers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Organisation",
                table: "AspNetUsers",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);
        }
    }
}
