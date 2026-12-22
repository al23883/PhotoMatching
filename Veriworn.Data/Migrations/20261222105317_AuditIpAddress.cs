using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Veriworn.Data.Migrations
{
    /// <inheritdoc />
    public partial class AuditIpAddress : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IpAddress",
                table: "AuditEvents",
                type: "nvarchar(45)",
                maxLength: 45,
                nullable: true);

            // Entries from before this column have it in their developer information. (EXEC: the column must exist before the
            // statement using it is read.)
            migrationBuilder.Sql("""
                EXEC(N'UPDATE AuditEvents SET IpAddress = LEFT(JSON_VALUE(DeveloperInformation, ''$.ipAddress''), 45)
                       WHERE ISJSON(DeveloperInformation) = 1')
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IpAddress",
                table: "AuditEvents");
        }
    }
}
