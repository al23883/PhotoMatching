using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wornprint.Data.Migrations
{
    /// <summary>
    /// Stage 2 of moving files into the database, run after LegacyFileImporter has copied the photos on disk in:
    /// every shirt photo and signature now has a stored file, and nothing reads a file path any more.
    /// </summary>
    public partial class DropFilePaths : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "FilePath", table: "ShirtImages");
            migrationBuilder.DropColumn(name: "FilePath", table: "SourceImages");

            migrationBuilder.DropForeignKey(name: "FK_ShirtImages_StoredFiles_FileId", table: "ShirtImages");
            migrationBuilder.DropForeignKey(name: "FK_Signatures_StoredFiles_FileId", table: "Signatures");
            migrationBuilder.DropIndex(name: "IX_ShirtImages_FileId", table: "ShirtImages");
            migrationBuilder.DropIndex(name: "IX_Signatures_FileId", table: "Signatures");

            migrationBuilder.AlterColumn<int>(name: "FileId", table: "ShirtImages", type: "int", nullable: false,
                oldClrType: typeof(int), oldType: "int", oldNullable: true);
            migrationBuilder.AlterColumn<int>(name: "FileId", table: "Signatures", type: "int", nullable: false,
                oldClrType: typeof(int), oldType: "int", oldNullable: true);

            migrationBuilder.CreateIndex(name: "IX_ShirtImages_FileId", table: "ShirtImages", column: "FileId");
            migrationBuilder.CreateIndex(name: "IX_Signatures_FileId", table: "Signatures", column: "FileId");
            migrationBuilder.AddForeignKey(name: "FK_ShirtImages_StoredFiles_FileId", table: "ShirtImages", column: "FileId",
                principalTable: "StoredFiles", principalColumn: "Id");
            migrationBuilder.AddForeignKey(name: "FK_Signatures_StoredFiles_FileId", table: "Signatures", column: "FileId",
                principalTable: "StoredFiles", principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(name: "FileId", table: "ShirtImages", type: "int", nullable: true,
                oldClrType: typeof(int), oldType: "int");
            migrationBuilder.AlterColumn<int>(name: "FileId", table: "Signatures", type: "int", nullable: true,
                oldClrType: typeof(int), oldType: "int");
            migrationBuilder.AddColumn<string>(name: "FilePath", table: "ShirtImages", type: "nvarchar(500)", maxLength: 500, nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<string>(name: "FilePath", table: "SourceImages", type: "nvarchar(600)", maxLength: 600, nullable: false, defaultValue: "");
        }
    }
}
