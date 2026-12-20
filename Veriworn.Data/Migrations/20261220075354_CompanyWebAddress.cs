using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Veriworn.Data.Migrations
{
    /// <inheritdoc />
    public partial class CompanyWebAddress : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CurrentCompanyId",
                table: "AspNetUsers");

            migrationBuilder.AddColumn<string>(
                name: "Slug",
                table: "Companies",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "");

            // Existing companies get a web address name made from their name, as CompanySlug.From does for new ones: lowercase
            // letters (accents dropped) and numbers, dashes between. A taken or reserved one gets the company's id on the end.
            migrationBuilder.Sql("""
                DECLARE @id int, @name varchar(200), @slug varchar(200), @i int, @c char(1);
                DECLARE companies CURSOR LOCAL STATIC FOR
                    SELECT Id, LOWER(CAST(REPLACE(REPLACE(Name, '''', ''), NCHAR(8217), '') COLLATE SQL_Latin1_General_CP1253_CI_AI AS varchar(200))) FROM Companies ORDER BY Id;
                OPEN companies;
                FETCH NEXT FROM companies INTO @id, @name;
                WHILE @@FETCH_STATUS = 0
                BEGIN
                    SELECT @slug = '', @i = 1;
                    WHILE @i <= LEN(@name)
                    BEGIN
                        SET @c = SUBSTRING(@name, @i, 1);
                        IF @c COLLATE Latin1_General_BIN LIKE '[a-z0-9]' SET @slug += @c;
                        ELSE IF @slug <> '' AND RIGHT(@slug, 1) <> '-' SET @slug += '-';
                        SET @i += 1;
                    END;
                    SET @slug = LEFT(@slug, 48);
                    IF RIGHT(@slug, 1) = '-' SET @slug = LEFT(@slug, LEN(@slug) - 1);
                    IF LEN(@slug) < 2 OR EXISTS (SELECT 1 FROM Companies WHERE Slug = @slug)
                        OR @slug IN ('about', 'accuracy', 'admin', 'api', 'app', 'assets', 'companies', 'company', 'dashboard', 'data', 'grading-guide',
                            'help', 'libraries', 'login', 'logout', 'new', 'profile', 'results', 'runs', 'settings', 'setup', 'shirt-sizes',
                            'shirts', 'signup', 'verify')
                        SET @slug = CASE WHEN @slug = '' THEN 'company' ELSE @slug END + '-' + CAST(@id AS varchar(11));
                    UPDATE Companies SET Slug = @slug WHERE Id = @id;
                    FETCH NEXT FROM companies INTO @id, @name;
                END;
                CLOSE companies;
                DEALLOCATE companies;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Companies_Slug",
                table: "Companies",
                column: "Slug",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Companies_Slug",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "Slug",
                table: "Companies");

            migrationBuilder.AddColumn<int>(
                name: "CurrentCompanyId",
                table: "AspNetUsers",
                type: "int",
                nullable: true);
        }
    }
}
