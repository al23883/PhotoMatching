using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wornprint.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Libraries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Location = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    LastIndexedUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Libraries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Shirts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Club = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Season = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    KitType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    Manufacturer = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    PlayerName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SquadNumber = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    NameOnBack = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FingerprintStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FingerprintUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FingerprintSummary = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FingerprintError = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Shirts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SourceImages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LibraryId = table.Column<int>(type: "int", nullable: false),
                    ExternalKey = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    FilePath = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: false),
                    ContentHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Caption = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    EventName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    EventDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Credit = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IndexedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Missing = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SourceImages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SourceImages_Libraries_LibraryId",
                        column: x => x.LibraryId,
                        principalTable: "Libraries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Runs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ShirtId = table.Column<int>(type: "int", nullable: false),
                    LibraryId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    StatusMessage = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    TotalImages = table.Column<int>(type: "int", nullable: false),
                    ScannedImages = table.Column<int>(type: "int", nullable: false),
                    CandidateCount = table.Column<int>(type: "int", nullable: false),
                    ComparedCount = table.Column<int>(type: "int", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    StartedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FinishedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Error = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ReportJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    InputTokens = table.Column<long>(type: "bigint", nullable: false),
                    OutputTokens = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Runs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Runs_Libraries_LibraryId",
                        column: x => x.LibraryId,
                        principalTable: "Libraries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Runs_Shirts_ShirtId",
                        column: x => x.ShirtId,
                        principalTable: "Shirts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ShirtFeatures",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ShirtId = table.Column<int>(type: "int", nullable: false),
                    Category = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Permanence = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Region = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Distinctiveness = table.Column<int>(type: "int", nullable: false),
                    BestViews = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedByUser = table.Column<bool>(type: "bit", nullable: false),
                    UserVerified = table.Column<bool>(type: "bit", nullable: false),
                    Disabled = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShirtFeatures", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ShirtFeatures_Shirts_ShirtId",
                        column: x => x.ShirtId,
                        principalTable: "Shirts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ShirtImages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ShirtId = table.Column<int>(type: "int", nullable: false),
                    FilePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    OriginalFileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    View = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UploadedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShirtImages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ShirtImages_Shirts_ShirtId",
                        column: x => x.ShirtId,
                        principalTable: "Shirts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Sightings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RunId = table.Column<int>(type: "int", nullable: false),
                    SourceImageId = table.Column<int>(type: "int", nullable: false),
                    PositionInFrame = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    KitDescription = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    SquadNumber = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    NameOnBack = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    ViewAngle = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Visibility = table.Column<int>(type: "int", nullable: false),
                    KitMatchesTarget = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IdentityMatchesTarget = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsCandidate = table.Column<bool>(type: "bit", nullable: false),
                    ContextClues = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sightings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Sightings_Runs_RunId",
                        column: x => x.RunId,
                        principalTable: "Runs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Sightings_SourceImages_SourceImageId",
                        column: x => x.SourceImageId,
                        principalTable: "SourceImages",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Comparisons",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SightingId = table.Column<int>(type: "int", nullable: false),
                    Verdict = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Score = table.Column<int>(type: "int", nullable: false),
                    ModelConfidence = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    AngleAndConditions = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Assessment = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ScoringExplanation = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AdditionalObservationsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Review = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ReviewNote = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Comparisons", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Comparisons_Sightings_SightingId",
                        column: x => x.SightingId,
                        principalTable: "Sightings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FeatureFindings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ComparisonId = table.Column<int>(type: "int", nullable: false),
                    ShirtFeatureId = table.Column<int>(type: "int", nullable: true),
                    Result = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Certainty = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Observation = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Weight = table.Column<double>(type: "float", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeatureFindings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FeatureFindings_Comparisons_ComparisonId",
                        column: x => x.ComparisonId,
                        principalTable: "Comparisons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FeatureFindings_ShirtFeatures_ShirtFeatureId",
                        column: x => x.ShirtFeatureId,
                        principalTable: "ShirtFeatures",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Comparisons_SightingId",
                table: "Comparisons",
                column: "SightingId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FeatureFindings_ComparisonId",
                table: "FeatureFindings",
                column: "ComparisonId");

            migrationBuilder.CreateIndex(
                name: "IX_FeatureFindings_ShirtFeatureId",
                table: "FeatureFindings",
                column: "ShirtFeatureId");

            migrationBuilder.CreateIndex(
                name: "IX_Runs_LibraryId",
                table: "Runs",
                column: "LibraryId");

            migrationBuilder.CreateIndex(
                name: "IX_Runs_ShirtId",
                table: "Runs",
                column: "ShirtId");

            migrationBuilder.CreateIndex(
                name: "IX_ShirtFeatures_ShirtId",
                table: "ShirtFeatures",
                column: "ShirtId");

            migrationBuilder.CreateIndex(
                name: "IX_ShirtImages_ShirtId",
                table: "ShirtImages",
                column: "ShirtId");

            migrationBuilder.CreateIndex(
                name: "IX_Sightings_RunId",
                table: "Sightings",
                column: "RunId");

            migrationBuilder.CreateIndex(
                name: "IX_Sightings_SourceImageId",
                table: "Sightings",
                column: "SourceImageId");

            migrationBuilder.CreateIndex(
                name: "IX_SourceImages_ContentHash",
                table: "SourceImages",
                column: "ContentHash");

            migrationBuilder.CreateIndex(
                name: "IX_SourceImages_LibraryId_ExternalKey",
                table: "SourceImages",
                columns: new[] { "LibraryId", "ExternalKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FeatureFindings");

            migrationBuilder.DropTable(
                name: "ShirtImages");

            migrationBuilder.DropTable(
                name: "Comparisons");

            migrationBuilder.DropTable(
                name: "ShirtFeatures");

            migrationBuilder.DropTable(
                name: "Sightings");

            migrationBuilder.DropTable(
                name: "Runs");

            migrationBuilder.DropTable(
                name: "SourceImages");

            migrationBuilder.DropTable(
                name: "Shirts");

            migrationBuilder.DropTable(
                name: "Libraries");
        }
    }
}
