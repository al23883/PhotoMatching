using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wornprint.Data.Migrations
{
    /// <summary>
    /// Splits the dropdown values (Lookups) into their own tables: Countries, Teams, Competitions, Manufacturers and
    /// KitTypes, each with an alias table, and copies the existing values across with their ids.
    /// </summary>
    public partial class ReferenceDataTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Countries",
                columns: table => new
                {
                    CountryId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    IsoCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    NeedsReview = table.Column<bool>(type: "bit", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Countries", x => x.CountryId);
                });

            migrationBuilder.CreateTable(
                name: "KitTypes",
                columns: table => new
                {
                    KitTypeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KitTypes", x => x.KitTypeId);
                });

            migrationBuilder.CreateTable(
                name: "Manufacturers",
                columns: table => new
                {
                    ManufacturerId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    NeedsReview = table.Column<bool>(type: "bit", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Manufacturers", x => x.ManufacturerId);
                });

            migrationBuilder.CreateTable(
                name: "Competitions",
                columns: table => new
                {
                    CompetitionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    CountryId = table.Column<int>(type: "int", nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    NeedsReview = table.Column<bool>(type: "bit", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Competitions", x => x.CompetitionId);
                    table.ForeignKey(
                        name: "FK_Competitions_Countries_CountryId",
                        column: x => x.CountryId,
                        principalTable: "Countries",
                        principalColumn: "CountryId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CountryAliases",
                columns: table => new
                {
                    AliasId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CountryId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CountryAliases", x => x.AliasId);
                    table.ForeignKey(
                        name: "FK_CountryAliases_Countries_CountryId",
                        column: x => x.CountryId,
                        principalTable: "Countries",
                        principalColumn: "CountryId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Teams",
                columns: table => new
                {
                    TeamId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    IsNational = table.Column<bool>(type: "bit", nullable: false),
                    CountryId = table.Column<int>(type: "int", nullable: true),
                    Color1 = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: true),
                    Color2 = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    NeedsReview = table.Column<bool>(type: "bit", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Teams", x => x.TeamId);
                    table.ForeignKey(
                        name: "FK_Teams_Countries_CountryId",
                        column: x => x.CountryId,
                        principalTable: "Countries",
                        principalColumn: "CountryId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "KitTypeAliases",
                columns: table => new
                {
                    AliasId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KitTypeId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KitTypeAliases", x => x.AliasId);
                    table.ForeignKey(
                        name: "FK_KitTypeAliases_KitTypes_KitTypeId",
                        column: x => x.KitTypeId,
                        principalTable: "KitTypes",
                        principalColumn: "KitTypeId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ManufacturerAliases",
                columns: table => new
                {
                    AliasId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ManufacturerId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ManufacturerAliases", x => x.AliasId);
                    table.ForeignKey(
                        name: "FK_ManufacturerAliases_Manufacturers_ManufacturerId",
                        column: x => x.ManufacturerId,
                        principalTable: "Manufacturers",
                        principalColumn: "ManufacturerId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CompetitionAliases",
                columns: table => new
                {
                    AliasId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompetitionId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompetitionAliases", x => x.AliasId);
                    table.ForeignKey(
                        name: "FK_CompetitionAliases_Competitions_CompetitionId",
                        column: x => x.CompetitionId,
                        principalTable: "Competitions",
                        principalColumn: "CompetitionId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TeamAliases",
                columns: table => new
                {
                    AliasId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeamAliases", x => x.AliasId);
                    table.ForeignKey(
                        name: "FK_TeamAliases_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "TeamId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionAliases_CompetitionId",
                table: "CompetitionAliases",
                column: "CompetitionId");

            migrationBuilder.CreateIndex(
                name: "IX_CompetitionAliases_Name",
                table: "CompetitionAliases",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Competitions_CountryId",
                table: "Competitions",
                column: "CountryId");

            migrationBuilder.CreateIndex(
                name: "IX_Competitions_Name",
                table: "Competitions",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Countries_Name",
                table: "Countries",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CountryAliases_CountryId",
                table: "CountryAliases",
                column: "CountryId");

            migrationBuilder.CreateIndex(
                name: "IX_CountryAliases_Name",
                table: "CountryAliases",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KitTypeAliases_KitTypeId",
                table: "KitTypeAliases",
                column: "KitTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_KitTypeAliases_Name",
                table: "KitTypeAliases",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KitTypes_Name",
                table: "KitTypes",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ManufacturerAliases_ManufacturerId",
                table: "ManufacturerAliases",
                column: "ManufacturerId");

            migrationBuilder.CreateIndex(
                name: "IX_ManufacturerAliases_Name",
                table: "ManufacturerAliases",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Manufacturers_Name",
                table: "Manufacturers",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeamAliases_Name",
                table: "TeamAliases",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeamAliases_TeamId",
                table: "TeamAliases",
                column: "TeamId");

            migrationBuilder.CreateIndex(
                name: "IX_Teams_CountryId",
                table: "Teams",
                column: "CountryId");

            migrationBuilder.CreateIndex(
                name: "IX_Teams_Name",
                table: "Teams",
                column: "Name",
                unique: true);

            // Copy the dropdown values into the new tables, keeping each row's id so that PlayerShirtSizes.TeamId and
            // CompetitionId already point at the right Team and Competition. Lookups.Kind is stored as a number:
            // 0 KitType, 1 Manufacturer, 2 ClubCountry, 3 Competition. A ClubCountry row marked as a country becomes both a
            // Country (the place) and a national Team, both with the same id. The Lookups table stays as it is until the
            // code reading it has moved over.
            migrationBuilder.Sql("""
                SET IDENTITY_INSERT Countries ON;
                INSERT INTO Countries (CountryId, Name, IsoCode, SortOrder, NeedsReview, CreatedUtc)
                SELECT Id, Value, NULL, SortOrder, 0, SYSUTCDATETIME() FROM Lookups WHERE Kind = 2 AND IsCountry = 1;
                SET IDENTITY_INSERT Countries OFF;
                """);
            // A club's country is kept only when it really is a country row; a national team belongs to its own country.
            migrationBuilder.Sql("""
                SET IDENTITY_INSERT Teams ON;
                INSERT INTO Teams (TeamId, Name, IsNational, CountryId, Color1, Color2, SortOrder, NeedsReview, CreatedUtc)
                SELECT l.Id, l.Value, l.IsCountry,
                       CASE WHEN l.IsCountry = 1 THEN l.Id
                            WHEN EXISTS (SELECT 1 FROM Countries c WHERE c.CountryId = l.CountryId) THEN l.CountryId END,
                       l.Color1, l.Color2, l.SortOrder, 0, SYSUTCDATETIME()
                FROM Lookups l WHERE l.Kind = 2;
                SET IDENTITY_INSERT Teams OFF;
                """);
            migrationBuilder.Sql("""
                SET IDENTITY_INSERT Competitions ON;
                INSERT INTO Competitions (CompetitionId, Name, CountryId, SortOrder, NeedsReview, CreatedUtc)
                SELECT l.Id, l.Value,
                       CASE WHEN EXISTS (SELECT 1 FROM Countries c WHERE c.CountryId = l.CountryId) THEN l.CountryId END,
                       l.SortOrder, 0, SYSUTCDATETIME()
                FROM Lookups l WHERE l.Kind = 3;
                SET IDENTITY_INSERT Competitions OFF;
                """);
            migrationBuilder.Sql("""
                SET IDENTITY_INSERT Manufacturers ON;
                INSERT INTO Manufacturers (ManufacturerId, Name, SortOrder, NeedsReview, CreatedUtc)
                SELECT Id, Value, SortOrder, 0, SYSUTCDATETIME() FROM Lookups WHERE Kind = 1;
                SET IDENTITY_INSERT Manufacturers OFF;
                """);
            migrationBuilder.Sql("""
                SET IDENTITY_INSERT KitTypes ON;
                INSERT INTO KitTypes (KitTypeId, Name, SortOrder, CreatedUtc)
                SELECT Id, Value, SortOrder, SYSUTCDATETIME() FROM Lookups WHERE Kind = 0;
                SET IDENTITY_INSERT KitTypes OFF;
                """);
            // Common other names, so the first imports and AI answers already match.
            migrationBuilder.Sql("""
                INSERT INTO KitTypeAliases (KitTypeId, Name, CreatedUtc)
                SELECT k.KitTypeId, a.Alias, SYSUTCDATETIME()
                FROM KitTypes k JOIN (VALUES ('Goalkeeper', 'GK'), ('Goalkeeper', 'Keeper'), ('Goalkeeper', 'Goalie'),
                                             ('Third', '3rd')) a(Kit, Alias) ON a.Kit = k.Name;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CompetitionAliases");

            migrationBuilder.DropTable(
                name: "CountryAliases");

            migrationBuilder.DropTable(
                name: "KitTypeAliases");

            migrationBuilder.DropTable(
                name: "ManufacturerAliases");

            migrationBuilder.DropTable(
                name: "TeamAliases");

            migrationBuilder.DropTable(
                name: "Competitions");

            migrationBuilder.DropTable(
                name: "KitTypes");

            migrationBuilder.DropTable(
                name: "Manufacturers");

            migrationBuilder.DropTable(
                name: "Teams");

            migrationBuilder.DropTable(
                name: "Countries");
        }
    }
}
