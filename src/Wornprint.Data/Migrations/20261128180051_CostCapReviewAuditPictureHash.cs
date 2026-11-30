using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wornprint.Data.Migrations
{
    /// <inheritdoc />
    public partial class CostCapReviewAuditPictureHash : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "PictureHash",
                table: "SourceImages",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "CostCapReached",
                table: "Runs",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "CostCapUsd",
                table: "Runs",
                type: "decimal(12,4)",
                precision: 12,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReviewedBy",
                table: "Comparisons",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReviewedUtc",
                table: "Comparisons",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PictureHash",
                table: "SourceImages");

            migrationBuilder.DropColumn(
                name: "CostCapReached",
                table: "Runs");

            migrationBuilder.DropColumn(
                name: "CostCapUsd",
                table: "Runs");

            migrationBuilder.DropColumn(
                name: "ReviewedBy",
                table: "Comparisons");

            migrationBuilder.DropColumn(
                name: "ReviewedUtc",
                table: "Comparisons");
        }
    }
}
