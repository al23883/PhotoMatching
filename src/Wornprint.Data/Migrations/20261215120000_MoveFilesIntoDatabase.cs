using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wornprint.Data.Migrations
{
    /// <summary>
    /// Stage 1 of moving files into the database: adds StoredFiles / StoredFileContents, moves the logos and signatures
    /// (already bytes in the database) into them, and adds the FileId columns. The FilePath columns stay for now:
    /// LegacyFileImporter copies the photos on disk in before <see cref="DropFilePaths"/> removes them.
    /// </summary>
    public partial class MoveFilesIntoDatabase : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StoredFiles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Kind = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CompanyId = table.Column<int>(type: "int", nullable: true),
                    ShirtId = table.Column<int>(type: "int", nullable: true),
                    LibraryId = table.Column<int>(type: "int", nullable: true),
                    OwnerId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    FileName = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Length = table.Column<long>(type: "bigint", nullable: false),
                    Sha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    // Only while this migration runs: which old row each moved file came from.
                    LegacyKey = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StoredFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StoredFiles_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StoredFiles_Libraries_LibraryId",
                        column: x => x.LibraryId,
                        principalTable: "Libraries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StoredFiles_Shirts_ShirtId",
                        column: x => x.ShirtId,
                        principalTable: "Shirts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StoredFileContents",
                columns: table => new
                {
                    FileId = table.Column<int>(type: "int", nullable: false),
                    Data = table.Column<byte[]>(type: "varbinary(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StoredFileContents", x => x.FileId);
                    table.ForeignKey(
                        name: "FK_StoredFileContents_StoredFiles_FileId",
                        column: x => x.FileId,
                        principalTable: "StoredFiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddColumn<int>(name: "FileId", table: "SourceImages", type: "int", nullable: true);
            migrationBuilder.AddColumn<int>(name: "FileId", table: "Signatures", type: "int", nullable: true);
            migrationBuilder.AddColumn<int>(name: "SignatureFileId", table: "ShirtReports", type: "int", nullable: true);
            migrationBuilder.AddColumn<int>(name: "FileId", table: "ShirtImages", type: "int", nullable: true);
            migrationBuilder.AddColumn<int>(name: "LogoFileId", table: "Companies", type: "int", nullable: true);

            // ---- Move the bytes already in the database into StoredFiles -----------------------------------------
            // Company logos.
            migrationBuilder.Sql(@"
INSERT INTO StoredFiles (Kind, CompanyId, ShirtId, LibraryId, OwnerId, FileName, ContentType, Length, Sha256, CreatedUtc, LegacyKey)
SELECT 'CompanyLogo', c.Id, NULL, NULL, NULL, 'logo.png', ISNULL(c.LogoContentType, 'image/png'), DATALENGTH(c.LogoImage),
       CONVERT(nvarchar(64), HASHBYTES('SHA2_256', c.LogoImage), 2), ISNULL(c.LogoUpdatedUtc, SYSUTCDATETIME()), CONCAT('logo:', c.Id)
FROM Companies c WHERE c.LogoImage IS NOT NULL AND DATALENGTH(c.LogoImage) > 0;");
            migrationBuilder.Sql(@"
INSERT INTO StoredFileContents (FileId, Data)
SELECT f.Id, c.LogoImage FROM StoredFiles f JOIN Companies c ON f.LegacyKey = CONCAT('logo:', c.Id);");
            migrationBuilder.Sql(@"
UPDATE c SET LogoFileId = f.Id FROM Companies c JOIN StoredFiles f ON f.LegacyKey = CONCAT('logo:', c.Id);");

            // People's saved signatures: their own, so no company.
            migrationBuilder.Sql(@"
INSERT INTO StoredFiles (Kind, CompanyId, ShirtId, LibraryId, OwnerId, FileName, ContentType, Length, Sha256, CreatedUtc, LegacyKey)
SELECT 'UserSignature', NULL, NULL, NULL, s.OwnerId, 'signature.png', ISNULL(NULLIF(s.ContentType, ''), 'image/png'), DATALENGTH(s.Image),
       CONVERT(nvarchar(64), HASHBYTES('SHA2_256', s.Image), 2), s.CreatedUtc, CONCAT('sig:', s.Id)
FROM Signatures s;");
            migrationBuilder.Sql(@"
INSERT INTO StoredFileContents (FileId, Data)
SELECT f.Id, s.Image FROM StoredFiles f JOIN Signatures s ON f.LegacyKey = CONCAT('sig:', s.Id);");
            migrationBuilder.Sql(@"
UPDATE s SET FileId = f.Id FROM Signatures s JOIN StoredFiles f ON f.LegacyKey = CONCAT('sig:', s.Id);");

            // The signature copied onto each issued report: filed under the report's shirt and company.
            migrationBuilder.Sql(@"
INSERT INTO StoredFiles (Kind, CompanyId, ShirtId, LibraryId, OwnerId, FileName, ContentType, Length, Sha256, CreatedUtc, LegacyKey)
SELECT 'ReportSignature', r.CompanyId, r.ShirtId, NULL, r.IssuedById, 'signature.png', ISNULL(r.SignatureContentType, 'image/png'),
       DATALENGTH(r.SignatureImage), CONVERT(nvarchar(64), HASHBYTES('SHA2_256', r.SignatureImage), 2), r.IssuedUtc, CONCAT('rsig:', r.Id)
FROM ShirtReports r WHERE r.SignatureImage IS NOT NULL AND DATALENGTH(r.SignatureImage) > 0;");
            migrationBuilder.Sql(@"
INSERT INTO StoredFileContents (FileId, Data)
SELECT f.Id, r.SignatureImage FROM StoredFiles f JOIN ShirtReports r ON f.LegacyKey = CONCAT('rsig:', r.Id);");
            migrationBuilder.Sql(@"
UPDATE r SET SignatureFileId = f.Id FROM ShirtReports r JOIN StoredFiles f ON f.LegacyKey = CONCAT('rsig:', r.Id);");

            migrationBuilder.DropColumn(name: "LegacyKey", table: "StoredFiles");
            migrationBuilder.DropColumn(name: "LogoContentType", table: "Companies");
            migrationBuilder.DropColumn(name: "LogoImage", table: "Companies");
            migrationBuilder.DropColumn(name: "ContentType", table: "Signatures");
            migrationBuilder.DropColumn(name: "Image", table: "Signatures");
            migrationBuilder.DropColumn(name: "SignatureContentType", table: "ShirtReports");
            migrationBuilder.DropColumn(name: "SignatureImage", table: "ShirtReports");

            migrationBuilder.CreateIndex(name: "IX_SourceImages_FileId", table: "SourceImages", column: "FileId");
            migrationBuilder.CreateIndex(name: "IX_Signatures_FileId", table: "Signatures", column: "FileId");
            migrationBuilder.CreateIndex(name: "IX_ShirtReports_SignatureFileId", table: "ShirtReports", column: "SignatureFileId");
            migrationBuilder.CreateIndex(name: "IX_ShirtImages_FileId", table: "ShirtImages", column: "FileId");
            migrationBuilder.CreateIndex(name: "IX_Companies_LogoFileId", table: "Companies", column: "LogoFileId");
            migrationBuilder.CreateIndex(name: "IX_StoredFiles_CompanyId_Kind", table: "StoredFiles", columns: new[] { "CompanyId", "Kind" });
            migrationBuilder.CreateIndex(name: "IX_StoredFiles_LibraryId", table: "StoredFiles", column: "LibraryId");
            migrationBuilder.CreateIndex(name: "IX_StoredFiles_OwnerId", table: "StoredFiles", column: "OwnerId");
            migrationBuilder.CreateIndex(name: "IX_StoredFiles_ShirtId_Kind", table: "StoredFiles", columns: new[] { "ShirtId", "Kind" });

            migrationBuilder.AddForeignKey(name: "FK_Companies_StoredFiles_LogoFileId", table: "Companies", column: "LogoFileId",
                principalTable: "StoredFiles", principalColumn: "Id");
            migrationBuilder.AddForeignKey(name: "FK_ShirtImages_StoredFiles_FileId", table: "ShirtImages", column: "FileId",
                principalTable: "StoredFiles", principalColumn: "Id");
            migrationBuilder.AddForeignKey(name: "FK_ShirtReports_StoredFiles_SignatureFileId", table: "ShirtReports", column: "SignatureFileId",
                principalTable: "StoredFiles", principalColumn: "Id");
            migrationBuilder.AddForeignKey(name: "FK_Signatures_StoredFiles_FileId", table: "Signatures", column: "FileId",
                principalTable: "StoredFiles", principalColumn: "Id");
            migrationBuilder.AddForeignKey(name: "FK_SourceImages_StoredFiles_FileId", table: "SourceImages", column: "FileId",
                principalTable: "StoredFiles", principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Puts the logos and signatures back as bytes on their rows. Photos copied in from disk are not written
            // back out; their files were left on disk by the import.
            migrationBuilder.AddColumn<string>(name: "LogoContentType", table: "Companies", type: "nvarchar(50)", maxLength: 50, nullable: true);
            migrationBuilder.AddColumn<byte[]>(name: "LogoImage", table: "Companies", type: "varbinary(max)", nullable: true);
            migrationBuilder.AddColumn<string>(name: "ContentType", table: "Signatures", type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "image/png");
            migrationBuilder.AddColumn<byte[]>(name: "Image", table: "Signatures", type: "varbinary(max)", nullable: false, defaultValue: new byte[0]);
            migrationBuilder.AddColumn<string>(name: "SignatureContentType", table: "ShirtReports", type: "nvarchar(60)", maxLength: 60, nullable: true);
            migrationBuilder.AddColumn<byte[]>(name: "SignatureImage", table: "ShirtReports", type: "varbinary(max)", nullable: true);

            migrationBuilder.Sql(@"
UPDATE c SET LogoImage = d.Data, LogoContentType = f.ContentType
FROM Companies c JOIN StoredFiles f ON f.Id = c.LogoFileId JOIN StoredFileContents d ON d.FileId = f.Id;");
            migrationBuilder.Sql(@"
UPDATE s SET Image = d.Data, ContentType = f.ContentType
FROM Signatures s JOIN StoredFiles f ON f.Id = s.FileId JOIN StoredFileContents d ON d.FileId = f.Id;");
            migrationBuilder.Sql(@"
UPDATE r SET SignatureImage = d.Data, SignatureContentType = f.ContentType
FROM ShirtReports r JOIN StoredFiles f ON f.Id = r.SignatureFileId JOIN StoredFileContents d ON d.FileId = f.Id;");

            migrationBuilder.DropForeignKey(name: "FK_Companies_StoredFiles_LogoFileId", table: "Companies");
            migrationBuilder.DropForeignKey(name: "FK_ShirtImages_StoredFiles_FileId", table: "ShirtImages");
            migrationBuilder.DropForeignKey(name: "FK_ShirtReports_StoredFiles_SignatureFileId", table: "ShirtReports");
            migrationBuilder.DropForeignKey(name: "FK_Signatures_StoredFiles_FileId", table: "Signatures");
            migrationBuilder.DropForeignKey(name: "FK_SourceImages_StoredFiles_FileId", table: "SourceImages");

            migrationBuilder.DropTable(name: "StoredFileContents");
            migrationBuilder.DropTable(name: "StoredFiles");

            migrationBuilder.DropIndex(name: "IX_SourceImages_FileId", table: "SourceImages");
            migrationBuilder.DropIndex(name: "IX_Signatures_FileId", table: "Signatures");
            migrationBuilder.DropIndex(name: "IX_ShirtReports_SignatureFileId", table: "ShirtReports");
            migrationBuilder.DropIndex(name: "IX_ShirtImages_FileId", table: "ShirtImages");
            migrationBuilder.DropIndex(name: "IX_Companies_LogoFileId", table: "Companies");

            migrationBuilder.DropColumn(name: "FileId", table: "SourceImages");
            migrationBuilder.DropColumn(name: "FileId", table: "Signatures");
            migrationBuilder.DropColumn(name: "SignatureFileId", table: "ShirtReports");
            migrationBuilder.DropColumn(name: "FileId", table: "ShirtImages");
            migrationBuilder.DropColumn(name: "LogoFileId", table: "Companies");
        }
    }
}
