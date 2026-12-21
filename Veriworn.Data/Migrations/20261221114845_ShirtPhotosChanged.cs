using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Veriworn.Data.Migrations
{
    /// <inheritdoc />
    public partial class ShirtPhotosChanged : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "PhotosChangedUtc",
                table: "Shirts",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PhotosChangedUtc",
                table: "Shirts");
        }
    }
}
