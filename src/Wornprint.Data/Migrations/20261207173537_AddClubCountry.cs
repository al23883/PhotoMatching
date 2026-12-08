using Microsoft.EntityFrameworkCore.Migrations;
using Wornprint.Core.Domain;

#nullable disable

namespace Wornprint.Data.Migrations
{
    /// <inheritdoc />
    /// <summary>
    /// Clubs become "clubs and countries": shirts and dropdown values get an IsCountry flag (the lookup kind "Club" is now
    /// "ClubCountry", same stored number), and every FIFA national team is added to the dropdown.
    /// </summary>
    public partial class AddClubCountry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsCountry",
                table: "Shirts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsCountry",
                table: "Lookups",
                type: "bit",
                nullable: false,
                defaultValue: false);

            // The national teams. A value already there under that name (e.g. "England" added by hand as a club) is
            // marked as a country instead of being added twice.
            var kind = (int)LookupKind.ClubCountry;
            for (var i = 0; i < LookupSeed.Countries.Length; i++)
            {
                var (name, c1, c2) = LookupSeed.Countries[i];
                static string Sql(string? v) => v is null ? "NULL" : $"N'{v.Replace("'", "''")}'";
                migrationBuilder.Sql($@"
IF EXISTS (SELECT 1 FROM [Lookups] WHERE [Kind] = {kind} AND [Value] = {Sql(name)})
    UPDATE [Lookups] SET [IsCountry] = 1 WHERE [Kind] = {kind} AND [Value] = {Sql(name)};
ELSE
    INSERT INTO [Lookups] ([Kind], [Value], [Color1], [Color2], [SortOrder], [IsCountry])
    VALUES ({kind}, {Sql(name)}, {Sql(c1)}, {Sql(c2)}, {i}, 1);");
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql($"DELETE FROM [Lookups] WHERE [Kind] = {(int)LookupKind.ClubCountry} AND [IsCountry] = 1;");

            migrationBuilder.DropColumn(
                name: "IsCountry",
                table: "Shirts");

            migrationBuilder.DropColumn(
                name: "IsCountry",
                table: "Lookups");
        }
    }
}
