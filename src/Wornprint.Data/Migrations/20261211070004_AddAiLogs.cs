using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wornprint.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAiLogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AiLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CallId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Turn = table.Column<int>(type: "int", nullable: false),
                    Stage = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Model = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    ItemId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    BatchId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MessageId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CompanyId = table.Column<int>(type: "int", nullable: true),
                    ShirtId = table.Column<int>(type: "int", nullable: true),
                    RunId = table.Column<int>(type: "int", nullable: true),
                    SourceImageId = table.Column<int>(type: "int", nullable: true),
                    SightingId = table.Column<int>(type: "int", nullable: true),
                    ComparisonId = table.Column<int>(type: "int", nullable: true),
                    StartedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DurationMs = table.Column<int>(type: "int", nullable: false),
                    RequestJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ResponseJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    StopReason = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    InputTokens = table.Column<long>(type: "bigint", nullable: false),
                    CacheReadTokens = table.Column<long>(type: "bigint", nullable: false),
                    CacheWriteTokens = table.Column<long>(type: "bigint", nullable: false),
                    OutputTokens = table.Column<long>(type: "bigint", nullable: false),
                    CostUsd = table.Column<decimal>(type: "decimal(12,6)", precision: 12, scale: 6, nullable: false),
                    Error = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiLogs", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AiLogs_CallId",
                table: "AiLogs",
                column: "CallId");

            migrationBuilder.CreateIndex(
                name: "IX_AiLogs_ComparisonId",
                table: "AiLogs",
                column: "ComparisonId");

            migrationBuilder.CreateIndex(
                name: "IX_AiLogs_RunId_Stage",
                table: "AiLogs",
                columns: new[] { "RunId", "Stage" });

            migrationBuilder.CreateIndex(
                name: "IX_AiLogs_ShirtId",
                table: "AiLogs",
                column: "ShirtId");

            migrationBuilder.CreateIndex(
                name: "IX_AiLogs_SightingId",
                table: "AiLogs",
                column: "SightingId");

            migrationBuilder.CreateIndex(
                name: "IX_AiLogs_SourceImageId",
                table: "AiLogs",
                column: "SourceImageId");

            migrationBuilder.CreateIndex(
                name: "IX_AiLogs_StartedUtc",
                table: "AiLogs",
                column: "StartedUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AiLogs");
        }
    }
}
